#region

#endregion

namespace Arch.Behaviors;

/// <summary>
/// How many implementations of <see cref="BehaviorDependency.InterfaceType"/> a dependency expects.
/// </summary>
public enum DependencyCardinality {
    /// <summary>
    /// A provider is required for single-value injection. If none is available in the pool, the dependent
    /// implementation is dropped, which may cascade to further implementations. Tied winners are reported separately.
    /// </summary>
    One,

    /// <summary>
    /// Zero or one implementation. May resolve to nothing without dropping the dependent.
    /// </summary>
    Optional,

    /// <summary>
    /// Any number of implementations, including zero. Never causes the dependent to be dropped.
    /// </summary>
    Many
}
