#region

#endregion

namespace Arch.Behaviors;

public partial class BehaviorRuntime {
    internal void ValidateResourceRequirements(BehaviorResolutionPlan plan) {
        foreach (var descriptor in plan.Survivors)
            foreach (var dependency in descriptor.ExternalDependencies)
                if (dependency.Source == DependencySource.Resource && !dependency.IsOptional &&
                    (!Resources.TryGetValue(dependency.DependencyType, out var value) || value is null))
                    throw new BehaviorInjectionException(descriptor.Type, dependency.DeclaringType,
                        dependency.FieldName, dependency.Source, dependency.DependencyType, "ResourceValidation",
                        plan.Report.Components, new InvalidOperationException("Required resource is missing or null."));
    }
}
