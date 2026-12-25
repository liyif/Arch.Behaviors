#region

using System.Reflection;

#endregion

namespace Arch.Behaviors;

/// <summary>Close only the frozen winners of generic dependencies. Ordinary references never participate in this DFS.</summary>
internal sealed class BehaviorSpecialization {
    private readonly FrozenBehaviorDescriptor[] _survivors;
    private readonly int[] _sparse;
    private readonly bool[] _unique;
    private readonly List<BehaviorAssemblyIssue> _issues;
    private readonly State[] _states;
    private enum State { Pending, Visiting, Closed, Failed }

    internal List<int> ValueOrder { get; } = new();

    internal BehaviorSpecialization(FrozenBehaviorDescriptor[] survivors, int[] sparse, bool[] unique,
        List<BehaviorAssemblyIssue> issues) {
        _survivors = survivors;
        _sparse = sparse;
        _unique = unique;
        _issues = issues;
        _states = new State[survivors.Length];
        for (var i = 0; i < survivors.Length; i++)
            if (survivors[i].Type.IsGenericTypeDefinition) Close(i);
    }

    private bool Close(int index) {
        if (_states[index] != State.Pending) return _states[index] == State.Closed;
        var descriptor = _survivors[index];
        _states[index] = State.Visiting;
        var parameters = descriptor.Type.GetGenericArguments();
        var arguments = new Type[parameters.Length];
        var failed = false;
        foreach (var parameter in parameters) {
            var position = parameter.GenericParameterPosition;
            var field = descriptor.BehaviorDependencies.First(x => x.ParameterIndex == position);
            var contract = field.InterfaceType;
            var constraint = parameter.GenericParameterAttributes;
            var needsClass = constraint.HasFlag(GenericParameterAttributes.ReferenceTypeConstraint);
            var needsStruct = constraint.HasFlag(GenericParameterAttributes.NotNullableValueTypeConstraint);
            if ((uint)contract.Id >= (uint)_unique.Length || !_unique[contract.Id]) {
                if (!needsClass && !needsStruct && descriptor.BehaviorDependencies
                    .All(d => d.ParameterIndex != position || d.Cardinality == DependencyCardinality.Optional))
                    arguments[position] = contract.Type;
                else Fail(null, "No unique implementation satisfies the type parameter.");
                continue;
            }

            var provider = _sparse[contract.Id];
            var candidate = _survivors[provider].Type;
            if (needsClass && candidate.IsValueType) Fail(candidate, "Expected a class.");
            else if (needsStruct && !candidate.IsValueType) Fail(candidate, "Expected a struct.");
            else if (_states[provider] == State.Visiting) Fail(candidate, "Recursive generic dependency.");
            else if (candidate.IsGenericTypeDefinition && !Close(provider)) Fail(candidate, "Selected implementation could not be closed.");
            else arguments[position] = _survivors[provider].Type;

            void Fail(Type? selected, string reason) {
                failed = true;
                _issues.Add(new BehaviorAssemblyIssue(descriptor.Type, BehaviorIssueKind.GenericClosure, "TypeClosure",
                    field.DeclaringType, field.FieldName, contract.Type, selected) {
                    TypeParameter = parameter.Name, ClosureFailure = reason
                });
            }
        }
        if (failed) {
            _states[index] = State.Failed;
            return false;
        }

        Type closed;
        try {
            closed = descriptor.Type.MakeGenericType(arguments);
        }
        catch (Exception error) when (error is ArgumentException or TypeLoadException) {
            // The CLR can reject a finite type, e.g. a struct whose nested layout is too large.
            _issues.Add(new BehaviorAssemblyIssue(descriptor.Type, BehaviorIssueKind.GenericClosure, "TypeClosure",
                Error: error) { ClosureFailure = error.Message });
            _states[index] = State.Failed;
            return false;
        }
        var factory = closed.GetMethod("__CreateBehavior", BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly)
            ?? throw new BehaviorAssemblyProtocolException($"Missing generated factory on '{closed}'.");
        _survivors[index] = descriptor.Close(closed, factory.CreateDelegate<Func<BehaviorBindingContext, IBehaviorInstance>>());
        if (arguments.Any(x => x.IsValueType)) ValueOrder.Add(index);
        _states[index] = State.Closed;
        return true;
    }

    internal static bool RequiresValue(FrozenBehaviorDescriptor consumer, FrozenBehaviorDependency field) {
        if (field.ParameterIndex < 0 || consumer.Type.ContainsGenericParameters) return false;
        var argument = consumer.Type.GetGenericArguments()[field.ParameterIndex];
        // T? with an explicit struct constraint has actual Nullable<T> storage.
        var parameter = consumer.Type.GetGenericTypeDefinition().GetGenericArguments()[field.ParameterIndex];
        return argument.IsValueType && !parameter.GenericParameterAttributes.HasFlag(GenericParameterAttributes.NotNullableValueTypeConstraint);
    }
}
