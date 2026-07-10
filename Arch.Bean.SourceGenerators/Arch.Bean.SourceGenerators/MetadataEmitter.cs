using System.Text;

namespace Arch.Bean.SourceGenerators.Arch.Bean.Generator;

/// <summary>
/// Emits the <c>public static BeanImplMetadata Metadata => new() { ... }</c> property for a bean impl.
/// This is the projection half of the generator: every value here comes straight from the
/// value-equatable <see cref="BeanModel"/>, with no further semantic queries.
/// </summary>
internal static class MetadataEmitter {
    private const string TypeId = "global::Arch.Bean.TypeId";
    private const string BeanImplMetadata = "global::Arch.Bean.BeanImplMetadata";
    private const string BeanDependency = "global::Arch.Bean.BeanDependency";
    private const string BeanComponentDependency = "global::Arch.Bean.BeanComponentDependency";
    private const string CardinalityEnum = "global::Arch.Bean.BeanDependency.CardinalityEnum";

    /// <summary>Appends the Metadata property, indented by <paramref name="indent"/> (in units of 4 spaces).</summary>
    public static void Append(StringBuilder sb, BeanModel model, int indent) {
        var pad = new string(' ', indent * 4);
        var pad1 = new string(' ', (indent + 1) * 4);
        var pad2 = new string(' ', (indent + 2) * 4);
        var pad3 = new string(' ', (indent + 3) * 4);

        // The impl's own fully-qualified name, used for Type and Factory.
        var selfFq = model.Namespace.Length == 0
            ? $"global::{model.ClassName}"
            : $"global::{model.Namespace}.{model.ClassName}";

        sb.Append(pad).Append("public static ").Append(BeanImplMetadata).AppendLine(" Metadata => new() {");

        sb.Append(pad1).Append("Type = typeof(").Append(selfFq).AppendLine("),");
        sb.Append(pad1).Append("Factory = ctx => new ").Append(selfFq).AppendLine("(ctx),");

        // Require / Except: component TypeIds.
        AppendTypeIdList(sb, "Require", model.RequireComponents, isBean: false, pad1, pad2);
        AppendTypeIdList(sb, "Except", model.ExceptComponents, isBean: false, pad1, pad2);

        sb.Append(pad1).Append("Priority = ").Append(model.Priority).AppendLine(",");

        // ImplementedInterfaces: bean TypeIds.
        AppendTypeIdList(sb, "ImplementedInterfaces", model.ImplementedInterfaces, isBean: true, pad1, pad2);

        // Dependencies: one BeanDependency per [Autowired] field.
        if (model.Autowired.Count == 0) {
            sb.Append(pad1).AppendLine("Dependencies = [],");
        }
        else {
            sb.Append(pad1).AppendLine("Dependencies = [");
            for (var i = 0; i < model.Autowired.Count; i++) {
                var dep = model.Autowired[i];
                var trailing = i == model.Autowired.Count - 1 ? "" : ",";
                sb.Append(pad2).Append("new ").Append(BeanDependency).AppendLine(" {");
                sb.Append(pad3).Append("Key = nameof(").Append(dep.FieldName).AppendLine("),");
                sb.Append(pad3).Append("InterfaceType = ").Append(TypeId)
                    .Append(".FromBean<").Append(dep.InterfaceFq).AppendLine(">(),");
                sb.Append(pad3).Append("Cardinality = ").Append(CardinalityEnum).Append('.')
                    .Append(CardinalityName(dep.Cardinality)).AppendLine();
                sb.Append(pad2).Append('}').AppendLine(trailing);
            }
            sb.Append(pad1).AppendLine("],");
        }

        // ComponentDependencies: one BeanComponentDependency per [Component] field.
        if (model.Components.Count == 0) {
            sb.Append(pad1).AppendLine("ComponentDependencies = []");
        }
        else {
            sb.Append(pad1).AppendLine("ComponentDependencies = [");
            for (var i = 0; i < model.Components.Count; i++) {
                var comp = model.Components[i];
                var trailing = i == model.Components.Count - 1 ? "" : ",";
                sb.Append(pad2).Append("new ").Append(BeanComponentDependency).AppendLine(" {");
                sb.Append(pad3).Append("Key = nameof(").Append(comp.FieldName).AppendLine("),");
                sb.Append(pad3).Append("ComponentType = ").Append(TypeId)
                    .Append(".FromComponent<").Append(comp.ComponentTypeFq).AppendLine(">()");
                sb.Append(pad2).Append('}').AppendLine(trailing);
            }
            sb.Append(pad1).AppendLine("]");
        }

        sb.Append(pad).AppendLine("};");
    }

    /// <summary>
    /// Emits a collection-expression initializer of TypeIds, choosing FromBean vs FromComponent.
    /// Empty lists collapse to <c>Name = [],</c>.
    /// </summary>
    private static void AppendTypeIdList(
        StringBuilder sb,
        string propertyName,
        EquatableArray<string> typeFqs,
        bool isBean,
        string pad1,
        string pad2) {
        if (typeFqs.Count == 0) {
            sb.Append(pad1).Append(propertyName).AppendLine(" = [],");
            return;
        }

        var factory = isBean ? "FromBean" : "FromComponent";
        sb.Append(pad1).Append(propertyName).AppendLine(" = [");
        for (var i = 0; i < typeFqs.Count; i++) {
            var trailing = i == typeFqs.Count - 1 ? "" : ",";
            sb.Append(pad2).Append(TypeId).Append('.').Append(factory)
                .Append('<').Append(typeFqs[i]).Append(">()").AppendLine(trailing);
        }
        sb.Append(pad1).AppendLine("],");
    }

    private static string CardinalityName(Cardinality c) => c switch {
        Cardinality.One => "One",
        Cardinality.Optional => "Optional",
        Cardinality.Many => "Many",
        _ => "One"
    };
}