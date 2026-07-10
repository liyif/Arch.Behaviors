using System.Text;

namespace Arch.Bean.SourceGenerators.Arch.Bean.Generator;

/// <summary>
/// Emits the <c>Wire(BeanGraph)</c> override. One assignment per [Autowired] field, dispatched by
/// cardinality: One → GetBean&lt;T&gt;, Optional → TryGetBean&lt;T&gt;, Many → GetBeanList&lt;T&gt;
/// (wrapped in Enumerable.ToArray when the field is an array).
/// </summary>
internal static class WireEmitter {
    private const string BeanGraph = "global::Arch.Bean.BeanGraph";
    private const string EnumerableToArray = "global::System.Linq.Enumerable.ToArray";

    public static void Append(StringBuilder sb, BeanModel model, int indent) {
        var pad = new string(' ', indent * 4);
        var pad1 = new string(' ', (indent + 1) * 4);

        sb.Append(pad).Append("protected internal override void Wire(")
            .Append(BeanGraph).AppendLine(" graph) {");

        if (model.Autowired.Count == 0) {
            sb.Append(pad1).AppendLine("// No [Autowired] fields on this impl.");
        }
        else {
            foreach (var dep in model.Autowired) {
                sb.Append(pad1).Append(dep.FieldName).Append(" = ")
                    .Append(Accessor(dep)).AppendLine(";");
            }
        }

        sb.Append(pad).AppendLine("}");
    }

    private static string Accessor(AutowiredField dep) => dep.Cardinality switch {
        Cardinality.One      => $"graph.GetBean<{dep.InterfaceFq}>()",
        Cardinality.Optional => $"graph.TryGetBean<{dep.InterfaceFq}>()",
        Cardinality.Many => dep.IsArray
            ? $"{EnumerableToArray}(graph.GetBeanList<{dep.InterfaceFq}>())"
            : $"graph.GetBeanList<{dep.InterfaceFq}>()",
        _                    => $"graph.GetBean<{dep.InterfaceFq}>()"
    };
}