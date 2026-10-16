using System;
using System.Linq;

namespace Arch.Behaviors.SourceGenerators;

/// <summary>
/// Fully-qualified, <c>global::</c>-prefixed type names used by the emitters when generating source,
/// stored explicitly because the generator does not reference the runtime assembly.
/// Keep these names aligned with runtime declarations and WellKnownSymbols. Generic-arity backticks are stripped (the emitters append the
/// type-parameter list themselves) and nested-type <c>+</c> separators are unmangled to <c>.</c>.
/// </summary>
internal static class GeneratedTypeNames {
    public const string Prefix = "global::";

    public static readonly string Chunk = Global("Arch.Core.Chunk");
    public static readonly string ComponentRef = Global("Arch.Behaviors.ComponentRef`1");
    public static readonly string BehaviorBindingContext = Global("Arch.Behaviors.BehaviorBindingContext");
    public static readonly string BehaviorGraph = Global("Arch.Behaviors.BehaviorGraph");
    public static readonly string BehaviorAttribute = Global("Arch.Behaviors.Attributes.BehaviorAttribute");
    public static readonly string RegisteredType = Global("Arch.Behaviors.RegisteredType");
    public static readonly string BehaviorDescriptor = Global("Arch.Behaviors.BehaviorDescriptor");
    public static readonly string BehaviorDependency = Global("Arch.Behaviors.BehaviorDependency");
    public static readonly string ExternalDependency = Global("Arch.Behaviors.ExternalDependency");
    public static readonly string DependencySource = Global("Arch.Behaviors.DependencySource");
    public static readonly string ComponentDependency = Global("Arch.Behaviors.ComponentDependency");
    public static readonly string DependencyCardinality = Global("Arch.Behaviors.DependencyCardinality");
    public static readonly string EnumerableToArray = Global("System.Linq.Enumerable") + ".ToArray";
    public static readonly string BehaviorCatalog = Global("Arch.Behaviors.BehaviorCatalog");
    public static readonly string ModuleInitializerAttribute = Global("System.Runtime.CompilerServices.ModuleInitializerAttribute");

    private static string Global(string name) {
        var tick = name.IndexOf('`');
        if (tick >= 0) name = name[..tick];
        return Prefix + name.Replace('+', '.');
    }
}
