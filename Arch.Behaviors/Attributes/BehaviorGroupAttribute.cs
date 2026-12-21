namespace Arch.Behaviors.Attributes;

/// <summary>Routes automatic registration to the specified group instead of the default catalog.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class BehaviorGroupAttribute<TGroup> : Attribute { }
