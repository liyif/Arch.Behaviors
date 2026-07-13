using System;
using System.Linq;

namespace Arch.Bean.SourceGenerators;

/// <summary>
/// Fully-qualified, <c>global::</c>-prefixed type names used by the emitters when generating source,
/// derived from <c>typeof(...).FullName</c> so renames and namespace moves stay in sync without
/// hand-edited string literals. Generic-arity backticks are stripped (the emitters append the
/// type-parameter list themselves) and nested-type <c>+</c> separators are unmangled to <c>.</c>.
/// </summary>
internal static class TypeNames {
    public const string Prefix = "global::";

    public static readonly string Chunk = Global("Arch.Core.Chunk");
    public static readonly string Ref = Global("Arch.Bean.Ref`1");
    public static readonly string BeanContext = Global("Arch.Bean.BeanContext");
    public static readonly string BeanGraph = Global("Arch.Bean.BeanGraph");
    public static readonly string BeanAttribute = Global("Arch.Bean.Attributes.BeanAttribute");
    public static readonly string TypeId = Global("Arch.Bean.TypeId");
    public static readonly string BeanImplMetadata = Global("Arch.Bean.BeanImplMetadata");
    public static readonly string BeanDependency = Global("Arch.Bean.BeanDependency");
    public static readonly string BeanComponentDependency = Global("Arch.Bean.BeanComponentDependency");
    public static readonly string CardinalityEnum = Global("Arch.Bean.BeanDependency.CardinalityEnum");
    public static readonly string EnumerableToArray = Global("System.Linq.Enumerable") + ".ToArray";
    public static readonly string BeanRegistry = Global("Arch.Bean.BeanRegistry");
    public static readonly string ModuleInitializerAttribute = Global("System.Runtime.CompilerServices.ModuleInitializerAttribute");

    private static string Global(string name) {
        var tick = name.IndexOf('`');
        if (tick >= 0) name = name[..tick];
        return Prefix + name.Replace('+', '.');
    }
}
