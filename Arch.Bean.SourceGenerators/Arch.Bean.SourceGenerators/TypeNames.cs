using System;
using System.Linq;
using Arch.Bean;
using Arch.Bean.Attributes;
using Arch.Core;

namespace Arch.Bean.SourceGenerators;

/// <summary>
/// Fully-qualified, <c>global::</c>-prefixed type names used by the emitters when generating source,
/// derived from <c>typeof(...).FullName</c> so renames and namespace moves stay in sync without
/// hand-edited string literals. Generic-arity backticks are stripped (the emitters append the
/// type-parameter list themselves) and nested-type <c>+</c> separators are unmangled to <c>.</c>.
/// </summary>
internal static class TypeNames {
    public const string Prefix = "global::";

    public static readonly string Chunk = Global(typeof(Chunk));
    public static readonly string Ref = Global(typeof(Ref<>));
    public static readonly string BeanContext = Global(typeof(BeanContext));
    public static readonly string BeanGraph = Global(typeof(BeanGraph));
    public static readonly string BeanAttribute = Global(typeof(BeanAttribute));
    public static readonly string TypeId = Global(typeof(TypeId));
    public static readonly string BeanImplMetadata = Global(typeof(BeanImplMetadata));
    public static readonly string BeanDependency = Global(typeof(BeanDependency));
    public static readonly string BeanComponentDependency = Global(typeof(BeanComponentDependency));
    public static readonly string CardinalityEnum = Global(typeof(BeanDependency.CardinalityEnum));
    public static readonly string EnumerableToArray = Global(typeof(Enumerable)) + ".ToArray";

    private static string Global(Type t) {
        var name = t.FullName!;
        var tick = name.IndexOf('`');
        if (tick >= 0) name = name[..tick];
        return Prefix + name.Replace('+', '.');
    }
}
