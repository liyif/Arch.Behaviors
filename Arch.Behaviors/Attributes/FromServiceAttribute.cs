namespace Arch.Behaviors.Attributes;

/// <summary>
/// Injects a service from the caller-owned IServiceProvider when a behavior graph is created.
/// Non-nullable fields require a registration; nullable fields allow absence.
/// Services are retained across graph rentals and are not disposed by the behavior runtime.
/// </summary>
[AttributeUsage(AttributeTargets.Field)]
public sealed class FromServiceAttribute : Attribute { }
