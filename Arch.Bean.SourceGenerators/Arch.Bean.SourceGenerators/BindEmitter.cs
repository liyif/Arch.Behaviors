using System.Text;

namespace Arch.Bean.SourceGenerators;

/// <summary>
/// Emits the <c>Bind(ref Chunk)</c> overrides for a bean impl.
/// Both are mechanical over the impl's [Component] fields:
/// <list type="bullet">
/// <item>Bind re-seats each Ref&lt;T&gt;</item>
/// </list>
/// </summary>
internal static class BindEmitter {

    /// <summary>Appends both overrides, indented by <paramref name="indent"/> (in units of 4 spaces).</summary>
    public static void Append(StringBuilder sb, BeanModel model, int indent) {
        AppendBind(sb, model, indent);
    }

    private static void AppendBind(StringBuilder sb, BeanModel model, int indent) {
        var pad = new string(' ', indent * 4);
        var pad1 = new string(' ', (indent + 1) * 4);

        var bindAccess = model.SameAssemblyAsBeanBase ? "protected internal override" : "protected override";
        sb.Append(pad).Append(bindAccess).Append(" void Bind(ref ")
            .Append(TypeNames.Chunk).AppendLine(" chunk) {");

        if (model.Components.Count == 0) {
            sb.Append(pad1).AppendLine("// No [Component] fields on this impl.");
        }
        else {
            foreach (var comp in model.Components) {
                // _field = new Ref<T>(chunk.GetArray<T>(), Context);
                sb.Append(pad1).Append(comp.FieldName).Append(" = new ").Append(TypeNames.Ref)
                    .Append('<').Append(comp.ComponentTypeFq).Append(">(chunk.GetArray<")
                    .Append(comp.ComponentTypeFq).AppendLine(">(), Context);");
            }
        }

        sb.Append(pad).AppendLine("}");
    }

}