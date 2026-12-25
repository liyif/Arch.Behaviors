#region

#endregion

namespace Arch.Behaviors;

/// <summary>Pure metadata compilation. No World, behavior factory, service provider or event is invoked.</summary>
internal static class BehaviorPlanCompiler {
    internal static BehaviorResolutionPlan Compile(IReadOnlyList<FrozenBehaviorDescriptor> descriptors,
        IReadOnlyList<FrozenRegisteredType> components, IReadOnlyDictionary<Type, object>? resources = null) {
        var present = components.Select(x => x.Id).ToHashSet();
        var dropped = descriptors.Select(x =>
            x.RequiredComponents.Any(t => !present.Contains(t.Id)) ||
            x.ComponentDependencies.Any(t => !present.Contains(t.ComponentType.Id)) ||
            x.ExcludedComponents.Any(t => present.Contains(t.Id))).ToArray();
        var providers = new Dictionary<int, List<int>>();
        for (var i = 0; i < descriptors.Count; i++)
            foreach (var contract in descriptors[i].Contracts) {
                if (!providers.TryGetValue(contract.Id, out var list)) providers[contract.Id] = list = new List<int>();
                list.Add(i);
            }

        while (true) {
            var unavailable = Enumerable.Range(0, descriptors.Count).Where(i => !dropped[i] &&
                descriptors[i].BehaviorDependencies.Any(dependency => dependency.Cardinality == DependencyCardinality.One &&
                    (!providers.TryGetValue(dependency.InterfaceType.Id, out var candidates) || candidates.All(j => dropped[j])))).ToArray();
            if (unavailable.Length == 0) break;
            foreach (var index in unavailable) dropped[index] = true;
        }

        var survivors = descriptors.Where((_, i) => !dropped[i]).ToArray();
        var dense = new int[descriptors.Count];
        var next = 0;
        for (var i = 0; i < descriptors.Count; i++)
            if (!dropped[i]) dense[i] = next++;
        var length = providers.Count == 0 ? 0 : providers.Keys.Max() + 1;
        var sparse = new int[length];
        Array.Fill(sparse, -1);
        var unique = new bool[length];
        var lists = new int[]?[length];
        foreach (var entry in providers) {
            var candidates = entry.Value.Where(i => !dropped[i]).ToArray();
            if (candidates.Length == 0) continue;
            lists[entry.Key] = candidates.Select(i => dense[i]).ToArray();
            var best = SelectWinner(descriptors, candidates, out var hasTie);
            sparse[entry.Key] = dense[best];
            unique[entry.Key] = !hasTie;
        }

        var staticIssues = new List<BehaviorAssemblyIssue>();
        IReadOnlyList<FrozenBehaviorDescriptor> planned = descriptors;
        var valueOrder = Array.Empty<int>();
        if (survivors.Any(d => d.Type.IsGenericTypeDefinition)) {
            var specialization = new BehaviorSpecialization(survivors, sparse, unique, staticIssues);
            valueOrder = specialization.ValueOrder.ToArray();
            planned = descriptors.Select((d, i) => dropped[i] ? d : survivors[dense[i]]).ToArray();
        }
        var implementationReports = planned.Select((descriptor, i) => new BehaviorImplementationReport(
            descriptor, !dropped[i], Exclusions(descriptor, descriptors, present, providers, dropped),
            Dependencies(descriptor))).ToArray();
        var contracts = descriptors.SelectMany(x => x.Contracts.Concat(x.BehaviorDependencies.Select(d => d.InterfaceType)))
            .Distinct().OrderBy(x => x.Type.AssemblyQualifiedName, StringComparer.Ordinal).Select(contract => {
                var original = providers.TryGetValue(contract.Id, out var values) ? values : new List<int>();
                var candidates = original.Where(i => !dropped[i]).ToArray();
                var status = candidates.Length == 0 ? BehaviorResolutionStatus.None
                    : unique[contract.Id] ? BehaviorResolutionStatus.Unique : BehaviorResolutionStatus.Ambiguous;
                var selected = status == BehaviorResolutionStatus.Unique ? survivors[sparse[contract.Id]].Type : null;
                return new BehaviorContractReport(contract.Type, status, selected,
                    candidates.Select(i => implementationReports[i]), original.Select(i => planned[i].Type));
            }).ToArray();
        var problems = survivors.SelectMany(descriptor => descriptor.BehaviorDependencies
            .Where(dependency => dependency.Cardinality != DependencyCardinality.Many &&
                (uint)dependency.InterfaceType.Id < (uint)unique.Length &&
                sparse[dependency.InterfaceType.Id] >= 0 && !unique[dependency.InterfaceType.Id])
            .Select(dependency => new BehaviorResolutionProblem(descriptor.Type, dependency.DeclaringType,
                dependency.FieldName, dependency.InterfaceType.Type,
                contracts.First(x => x.ContractType == dependency.InterfaceType.Type).Candidates.Select(x => x.ImplementationType))));
        var strongEdges = new List<BehaviorStrongDependency>();
        foreach (var descriptor in survivors) {
            foreach (var dependency in descriptor.BehaviorDependencies) {
                var id = dependency.InterfaceType.Id;
                if (dependency.Cardinality == DependencyCardinality.One || BehaviorSpecialization.RequiresValue(descriptor, dependency)) {
                    if (!unique[id]) staticIssues.Add(new BehaviorAssemblyIssue(descriptor.Type, BehaviorIssueKind.AmbiguousDependency,
                        "Plan", dependency.DeclaringType, dependency.FieldName, dependency.InterfaceType.Type));
                    else strongEdges.Add(new BehaviorStrongDependency(descriptor.Type, survivors[sparse[id]].Type, dependency.DeclaringType, dependency.FieldName));
                }
                else if (dependency.RequireAll)
                    foreach (var provider in (uint)id < (uint)lists.Length ? lists[id] ?? Array.Empty<int>() : Array.Empty<int>())
                        strongEdges.Add(new BehaviorStrongDependency(descriptor.Type, survivors[provider].Type, dependency.DeclaringType, dependency.FieldName));
            }
            foreach (var dependency in descriptor.ExternalDependencies)
                if (dependency.Source == DependencySource.Resource && !dependency.IsOptional &&
                    (resources is null || !resources.TryGetValue(dependency.DependencyType, out var value) || value is null))
                    staticIssues.Add(new BehaviorAssemblyIssue(descriptor.Type, BehaviorIssueKind.MissingResource, "ResourceValidation",
                        dependency.DeclaringType, dependency.FieldName, dependency.DependencyType,
                        Error: new BehaviorInjectionException(descriptor.Type, dependency.DeclaringType, dependency.FieldName,
                            dependency.Source, dependency.DependencyType, "ResourceValidation", components.Select(x => x.Type),
                            new InvalidOperationException("Required resource is missing or null."))));
        }
        var report = new BehaviorResolutionReport(components.Select(x => x.Type), implementationReports, contracts, problems, staticIssues, strongEdges);
        return new BehaviorResolutionPlan(survivors, sparse, unique, lists, report, valueOrder);
    }

    private static int SelectWinner(IReadOnlyList<FrozenBehaviorDescriptor> descriptors,
        int[] candidates, out bool hasTie) {
        var required = candidates.ToDictionary(i => i, i => descriptors[i].RequiredComponents
            .Concat(descriptors[i].ComponentDependencies.Select(x => x.ComponentType)).Select(x => x.Id).ToHashSet());
        var excluded = candidates.ToDictionary(i => i, i => descriptors[i].ExcludedComponents.Select(x => x.Id).ToHashSet());
        var frontier = candidates.Where(i => !candidates.Any(j => j != i &&
            required[j].IsSupersetOf(required[i]) && excluded[j].IsSupersetOf(excluded[i]) &&
            (required[j].Count > required[i].Count || excluded[j].Count > excluded[i].Count))).ToArray();
        var priority = frontier.Max(i => descriptors[i].Priority);
        var winners = frontier.Where(i => descriptors[i].Priority == priority).ToArray();
        hasTie = winners.Length != 1;
        return winners[0];
    }

    private static IEnumerable<BehaviorExclusionReport> Exclusions(FrozenBehaviorDescriptor descriptor,
        IReadOnlyList<FrozenBehaviorDescriptor> all, HashSet<int> present,
        Dictionary<int, List<int>> providers, bool[] dropped) {
        foreach (var component in descriptor.RequiredComponents
                     .Concat(descriptor.ComponentDependencies.Select(x => x.ComponentType)).Distinct())
            if (!present.Contains(component.Id)) {
                var field = descriptor.ComponentDependencies.FirstOrDefault(x => x.ComponentType == component).FieldName;
                yield return new BehaviorExclusionReport(BehaviorExclusionReason.MissingComponent, component.Type, field);
            }
        foreach (var component in descriptor.ExcludedComponents.Distinct())
            if (present.Contains(component.Id))
                yield return new BehaviorExclusionReport(BehaviorExclusionReason.ExcludedComponentPresent, component.Type, null);
        foreach (var dependency in descriptor.BehaviorDependencies.Where(x => x.Cardinality == DependencyCardinality.One)) {
            var registered = providers.TryGetValue(dependency.InterfaceType.Id, out var values) ? values : new List<int>();
            if (registered.All(i => dropped[i]))
                yield return new BehaviorExclusionReport(BehaviorExclusionReason.MissingRequiredBehavior,
                    dependency.InterfaceType.Type, dependency.FieldName, registered.Select(i => all[i].Type));
        }
    }

    private static IEnumerable<BehaviorDependencyReport> Dependencies(FrozenBehaviorDescriptor descriptor) {
        foreach (var dependency in descriptor.ComponentDependencies)
            yield return new BehaviorDependencyReport(dependency.DeclaringType, dependency.FieldName,
                dependency.ComponentType.Type, DependencySource.Component);
        foreach (var dependency in descriptor.BehaviorDependencies)
            yield return new BehaviorDependencyReport(dependency.DeclaringType, dependency.FieldName,
                dependency.InterfaceType.Type, DependencySource.Behavior,
                dependency.Cardinality == DependencyCardinality.Optional, dependency.Cardinality, dependency.RequireAll);
        foreach (var dependency in descriptor.ExternalDependencies)
            yield return new BehaviorDependencyReport(dependency.DeclaringType, dependency.FieldName,
                dependency.DependencyType, dependency.Source, dependency.IsOptional);
    }
}
