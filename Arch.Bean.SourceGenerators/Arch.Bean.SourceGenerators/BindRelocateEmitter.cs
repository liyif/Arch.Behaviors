using System.Text;

namespace Arch.Bean.SourceGenerators;

/// <summary>
/// Emits the <c>Bind(ref Chunk)</c> and <c>Relocate(int)</c> overrides for a bean impl.
/// Both are mechanical over the impl's [Component] fields:
/// <list type="bullet">
/// <item>Bind re-seats each Ref&lt;T&gt; against the chunk's component array at slot 0.</item>
/// <item>Relocate re-points each existing Ref&lt;T&gt; at a new slot.</item>
/// </list>
/// </summary>
internal static class BindRelocateEmitter {
    private const string Chunk = "global::Arch.Core.Chunk";
    private const string Ref = "global::Arch.Bean.Ref";

    /// <summary>Appends both overrides, indented by <paramref name="indent"/> (in units of 4 spaces).</summary>
    public static void Append(StringBuilder sb, BeanModel model, int indent) {
        AppendBind(sb, model, indent);
        sb.AppendLine();
        AppendRelocate(sb, model, indent);
    }

    private static void AppendBind(StringBuilder sb, BeanModel model, int indent) {
        var pad = new string(' ', indent * 4);
        var pad1 = new string(' ', (indent + 1) * 4);

        sb.Append(pad).Append("protected internal override void Bind(ref ")
            .Append(Chunk).AppendLine(" chunk) {");

        if (model.Components.Count == 0) {
            sb.Append(pad1).AppendLine("// No [Component] fields on this impl.");
        }
        else {
            foreach (var comp in model.Components) {
                // _field = new Ref<T>(chunk.GetArray<T>(), 0);
                sb.Append(pad1).Append(comp.FieldName).Append(" = new ").Append(Ref)
                    .Append('<').Append(comp.ComponentTypeFq).Append(">(chunk.GetArray<")
                    .Append(comp.ComponentTypeFq).AppendLine(">(), 0);");
            }
        }

        sb.Append(pad).AppendLine("}");
    }

    private static void AppendRelocate(StringBuilder sb, BeanModel model, int indent) {
        var pad = new string(' ', indent * 4);
        var pad1 = new string(' ', (indent + 1) * 4);

        sb.Append(pad).AppendLine("protected internal override void Relocate(int slot) {");

        if (model.Components.Count == 0) {
            sb.Append(pad1).AppendLine("// No [Component] fields on this impl.");
        }
        else {
            foreach (var comp in model.Components) {
                // _field.Relocate(slot);
                sb.Append(pad1).Append(comp.FieldName).AppendLine(".Relocate(slot);");
            }
        }

        sb.Append(pad).AppendLine("}");
    }
}