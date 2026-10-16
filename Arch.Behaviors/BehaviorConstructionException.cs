#region

#endregion

namespace Arch.Behaviors;

/// <summary>Preserves the failed assembly operation and the original exception.</summary>
public sealed class BehaviorConstructionException : InvalidOperationException {
    internal BehaviorConstructionException(Type? implementation, IEnumerable<Type> components, Exception error)
        : base($"GraphConstruction failed for '{implementation}' on [{string.Join(", ", components.Select(x => x.FullName))}]: {error.Message}", error) {
        ImplementationType = implementation;
    }
    public Type? ImplementationType { get; }
}
