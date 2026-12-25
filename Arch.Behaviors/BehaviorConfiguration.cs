#region

using Arch.Core;

#endregion

namespace Arch.Behaviors;

/// <summary>Owns execution metadata that is never exposed through the public declaration API.</summary>
internal sealed class BehaviorConfiguration {
    public BehaviorConfiguration(IEnumerable<BehaviorDescriptor> source, bool automaticOrder) {
        var descriptors = source.Select(x => new FrozenBehaviorDescriptor(Clone(x))).ToArray();
        var implementations = new HashSet<Type>();
        var contractIds = new TypeIdentities();
        var componentIds = new TypeIdentities();
        foreach (var descriptor in descriptors) {
            if (!implementations.Add(descriptor.Type))
                throw Invalid(descriptor.Type, "duplicate concrete implementation");
            if (descriptor.SchemaVersion != BehaviorDescriptor.CurrentSchemaVersion)
                throw Invalid(descriptor.Type, $"metadata schema {descriptor.SchemaVersion} does not match {BehaviorDescriptor.CurrentSchemaVersion}; rebuild with the matching source generator");
            var type = descriptor.Type;
            if (type.IsAbstract || (type.IsGenericType && !type.IsGenericTypeDefinition) ||
                !(type.IsValueType ? typeof(IBehaviorInstance) : typeof(BehaviorBase)).IsAssignableFrom(type))
                throw Invalid(type, "expected a concrete BehaviorBase class or generated behavior struct, registered by definition");
            if (type.IsValueType && (typeof(IDisposable).IsAssignableFrom(type) || typeof(IAsyncDisposable).IsAssignableFrom(type)))
                throw Invalid(type, "behavior values cannot own resources");
            var parameters = type.GetGenericArguments();
            foreach (var parameter in parameters) {
                var fields = descriptor.BehaviorDependencies.Where(d => d.ParameterIndex == parameter.GenericParameterPosition);
                if (!fields.Any() || fields.Any(d => !parameter.GetGenericParameterConstraints().Contains(d.InterfaceType.Type)))
                    throw Invalid(type, $"missing or incompatible binding for '{parameter.Name}'");
            }
            if (descriptor.Contracts.Count == 0)
                throw Invalid(descriptor.Type, "at least one business contract is required");
            foreach (var member in descriptor.ComponentDependencies.Select(x => (x.DeclaringType, x.FieldName))
                         .Concat(descriptor.BehaviorDependencies.Select(x => (x.DeclaringType, x.FieldName)))
                         .Concat(descriptor.ExternalDependencies.Select(x => (x.DeclaringType, x.FieldName))))
                if (string.IsNullOrWhiteSpace(member.FieldName) || (member.DeclaringType != type &&
                    (!member.DeclaringType.IsClass || !member.DeclaringType.IsAssignableFrom(type))))
                    throw Invalid(descriptor.Type, "invalid dependency field identity");
            foreach (var contract in descriptor.Contracts) {
                ValidateContract(contract, descriptor.Type, contractIds);
                if (!contract.Type.IsAssignableFrom(descriptor.Type))
                    throw Invalid(descriptor.Type, $"does not implement contract '{contract.Type}'");
            }
            foreach (var dependency in descriptor.BehaviorDependencies) {
                if (dependency.ParameterIndex < -1 || dependency.ParameterIndex >= parameters.Length ||
                    (dependency.ParameterIndex >= 0 && dependency.Cardinality == DependencyCardinality.Many))
                    throw Invalid(type, "invalid generic dependency");
                ValidateContract(dependency.InterfaceType, descriptor.Type, contractIds);
                if (!Enum.IsDefined(typeof(DependencyCardinality), dependency.Cardinality))
                    throw Invalid(descriptor.Type, "invalid dependency cardinality");
                if (dependency.RequireAll && dependency.Cardinality != DependencyCardinality.Many)
                    throw Invalid(descriptor.Type, "RequireAll is only valid for Many");
            }
            foreach (var component in descriptor.RequiredComponents.Concat(descriptor.ExcludedComponents)
                         .Concat(descriptor.ComponentDependencies.Select(x => x.ComponentType)))
            {
                ValidateIdentity(component, descriptor.Type, componentIds);
                if (!ComponentRegistry.TryGet(component.Type, out var actual) || actual.Id != component.Id)
                    throw Invalid(descriptor.Type, $"component '{component.Type}' does not match its registered id {component.Id}");
            }
            if (descriptor.RequiredComponents.Concat(descriptor.ComponentDependencies.Select(x => x.ComponentType))
                .Any(x => descriptor.ExcludedComponents.Contains(x)))
                throw Invalid(descriptor.Type, "component is both required and excluded");
            foreach (var dependency in descriptor.ExternalDependencies)
                if (dependency.Source is not DependencySource.Service and not DependencySource.Resource)
                    throw Invalid(descriptor.Type, "invalid external dependency source");
                else if (typeof(IBehavior).IsAssignableFrom(dependency.DependencyType))
                    throw Invalid(descriptor.Type, "external dependency cannot target a behavior type");
        }
        if (automaticOrder) {
            descriptors = descriptors.OrderBy(x => x.Type.Assembly.FullName, StringComparer.Ordinal)
                .ThenBy(x => x.Type.FullName, StringComparer.Ordinal).ToArray();
            if (descriptors.GroupBy(x => x.Type.AssemblyQualifiedName).Any(group => group.Count() > 1))
                throw new ArgumentException("Automatic behavior catalog has conflicting stable type identities.", nameof(source));
        }
        Descriptors = Array.AsReadOnly(descriptors);
    }

    // Only runtime internals receive these owned copies. Public exports are separately cloned.
    internal IReadOnlyList<FrozenBehaviorDescriptor> Descriptors { get; }

    internal IReadOnlyList<BehaviorDescriptor> Export() => Array.AsReadOnly(Descriptors.Select(x => x.Export()).ToArray());

    private static BehaviorDescriptor Clone(BehaviorDescriptor source) {
        if (source is null) throw new ArgumentException("Behavior descriptors cannot contain null.");
        var type = source.Type ?? throw new ArgumentException("Behavior implementation type is required.");
        if (source.Factory is null) throw Invalid(type, "factory is required");
        return new BehaviorDescriptor {
            Type = type,
            SchemaVersion = source.SchemaVersion,
            Factory = source.Factory,
            Priority = source.Priority,
            Contracts = Copy(source.Contracts, x => CopyType(x, type), type),
            RequiredComponents = Copy(source.RequiredComponents, x => CopyType(x, type), type),
            ExcludedComponents = Copy(source.ExcludedComponents, x => CopyType(x, type), type),
            ComponentDependencies = Copy(source.ComponentDependencies, x => x is null
                ? throw Invalid(type, "null component dependency")
                : x with { ComponentType = CopyType(x.ComponentType, type), DeclaringType = x.DeclaringType ?? type }, type),
            BehaviorDependencies = Copy(source.BehaviorDependencies, x => x is null
                ? throw Invalid(type, "null behavior dependency")
                : x with { InterfaceType = CopyType(x.InterfaceType, type), DeclaringType = x.DeclaringType ?? type }, type),
            ExternalDependencies = Copy(source.ExternalDependencies, x => x is null || x.DependencyType is null
                ? throw Invalid(type, "invalid external dependency")
                : x with { DeclaringType = x.DeclaringType ?? type }, type)
        };
    }

    private static IReadOnlyList<T> Copy<T>(IReadOnlyList<T> source, Func<T, T> clone, Type type) {
        if (source is null) throw Invalid(type, "metadata collections cannot be null");
        return Array.AsReadOnly(source.Select(clone).ToArray());
    }

    private static RegisteredType CopyType(RegisteredType value, Type implementation) {
        if (value is null || value.Type is null) throw Invalid(implementation, "registered type is required");
        return value with { };
    }

    private static void ValidateContract(FrozenRegisteredType value, Type implementation, TypeIdentities identities) {
        ValidateIdentity(value, implementation, identities);
        if (!BehaviorCatalog.MatchesCollectionFactory(value.Id, value.CollectionFactory)) throw Invalid(implementation, "canonical contract collection factory is required; use RegisteredType.FromContract<T>()");
        if (!BehaviorCatalog.MatchesContractIdentity(value.Type, value.Id))
            throw Invalid(implementation, $"contract '{value.Type}' does not match its registered id {value.Id}");
        if (!value.Type.IsInterface || value.Type == typeof(IBehavior) || value.Type == typeof(IBehaviorInstance) || !typeof(IBehavior).IsAssignableFrom(value.Type))
            throw Invalid(implementation, $"'{value.Type}' is not a business contract");
    }

    private static void ValidateIdentity(FrozenRegisteredType value, Type implementation, TypeIdentities identities) {
        if (value.Id < 0 || value.Id == int.MaxValue)
            throw Invalid(implementation, $"invalid registered id {value.Id}");
        if (identities.ById.TryGetValue(value.Id, out var existing) && existing != value.Type)
            throw Invalid(implementation, $"registered id {value.Id} identifies both '{existing}' and '{value.Type}'");
        if (identities.ByType.TryGetValue(value.Type, out var existingId) && existingId != value.Id)
            throw Invalid(implementation, $"type '{value.Type}' has conflicting ids {existingId} and {value.Id}");
        identities.ById[value.Id] = value.Type;
        identities.ByType[value.Type] = value.Id;
    }

    private sealed class TypeIdentities {
        internal Dictionary<int, Type> ById { get; } = new();
        internal Dictionary<Type, int> ByType { get; } = new();
    }

    private static ArgumentException Invalid(Type type, string reason) =>
        new($"Invalid behavior descriptor for '{type}': {reason}.", "descriptors");
}
