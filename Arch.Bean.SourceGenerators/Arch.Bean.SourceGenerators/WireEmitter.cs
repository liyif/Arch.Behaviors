using System.Text;

namespace Arch.Bean.SourceGenerators;

/// <summary>
/// Emits the <c>Wire(BeanGraph)</c> override. One assignment per [Autowired] field, dispatched by
/// cardinality: One → GetBean&lt;T&gt;, Optional → TryGetBean&lt;T&gt;, Many → GetBeanList&lt;T&gt;
/// (wrapped in Enumerable.ToArray when the field is an array).
/// </summary>
internal static class WireEmitter {

    public static void Append(StringBuilder sb, BeanModel model, int indent) {
        var pad = new string(' ', indent * 4);
        var pad1 = new string(' ', (indent + 1) * 4);

        var wireAccess = model.SameAssemblyAsBeanBase ? "protected internal override" : "protected override";
        sb.Append(pad).Append(wireAccess).Append(" void Wire(")
            .Append(TypeNames.BeanGraph).AppendLine(" graph) {");

        var empty = model.Autowired.Count == 0 && model.Resources.Count == 0;
        if (empty) {
            sb.Append(pad1).AppendLine("// No [Autowired] or [Resource] fields on this impl.");
        }
        else {
            foreach (var dep in model.Autowired)
                sb.Append(pad1).Append(dep.FieldName).Append(" = ")
                    .Append(Accessor(dep)).AppendLine(";");

            foreach (var res in model.Resources) {
                // Context.GetResource<T>() returns T?; add ! for non-nullable fields.
                var bang = res.IsNullable ? "" : "!";
                sb.Append(pad1).Append(res.FieldName).Append(" = Context.GetResource<")
                    .Append(res.ResourceTypeFq).Append(">()").Append(bang).AppendLine(";");
            }
        }

        sb.Append(pad).AppendLine("}");
    }

    private static string Accessor(AutowiredField dep) => dep.Cardinality switch {
        Cardinality.One      => $"graph.GetBean<{dep.InterfaceFq}>()",
        Cardinality.Optional => $"graph.TryGetBean<{dep.InterfaceFq}>()",
        Cardinality.Many => dep.IsArray
            ? $"{TypeNames.EnumerableToArray}(graph.GetBeanList<{dep.InterfaceFq}>())"
            : $"graph.GetBeanList<{dep.InterfaceFq}>()",
        _                    => $"graph.GetBean<{dep.InterfaceFq}>()"
    };
}