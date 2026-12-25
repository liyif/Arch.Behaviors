using System.Text;

namespace Arch.Behaviors.SourceGenerators;

/// <summary>
/// Emits the <c>BindComponents(ref Chunk)</c> overrides for a behavior impl.
/// Binding is mechanical over the impl's [FromComponent] fields:
/// <list type="bullet">
/// <item>BindComponents re-seats each ComponentRef&lt;T&gt;</item>
/// </list>
/// </summary>
internal static class ComponentBindingEmitter {

    /// <summary>Appends the binding override, indented by <paramref name="indent"/> (in units of 4 spaces).</summary>
    public static void Append(StringBuilder sb, BehaviorDeclarationModel model, int indent) {
        AppendBind(sb, model, indent);
    }

    private static void AppendBind(StringBuilder sb, BehaviorDeclarationModel model, int indent) {
        var pad = new string(' ', indent * 4);
        var pad1 = new string(' ', (indent + 1) * 4);

        sb.Append(pad).Append(model.MethodPrefix).Append("BindComponents(ref ")
            .Append(GeneratedTypeNames.Chunk).AppendLine(" chunk) {");

        if (model.BaseTemplateType is not null) sb.Append(pad1).AppendLine("base.BindComponents(ref chunk);");

        if (model.ComponentBindings.Count == 0) {
            sb.Append(pad1).AppendLine("// No [FromComponent] fields on this impl.");
        }
        else {
            foreach (var comp in model.ComponentBindings) {
                // _field = new ComponentRef<T>(chunk.GetArray<T>(), Binding);
                sb.Append(pad1).Append("this.").Append(comp.FieldName).Append(" = new ").Append(GeneratedTypeNames.ComponentRef)
                    .Append('<').Append(comp.ComponentTypeName).Append(">(chunk.GetArray<")
                    .Append(comp.ComponentTypeName).AppendLine(">(), Binding);");
            }
        }

        foreach (var dep in model.BehaviorInjections) {
            if (dep.ParameterIndex < 0) continue;
            sb.Append(pad1).Append("global::Arch.Behaviors.BehaviorValue.")
                .Append(dep.NullableValue ? "BindNullable" : "Bind")
                .Append("(ref this.").Append(dep.FieldName).AppendLine(", ref chunk);");
        }
        sb.Append(pad).AppendLine("}");
    }

}
