using System.Text;

namespace Arch.Behaviors.SourceGenerators;

/// <summary>External resolution is completed before generated behavior reference assignments.</summary>
internal static class DependencyInjectionEmitter {
    public static void Append(StringBuilder sb, BehaviorDeclarationModel model, int indent) {
        var pad = new string(' ', indent * 4);
        var body = pad + "    ";
        var access = model.SameAssemblyAsBehaviorBase ? "protected internal override" : "protected override";
        var owner = model.ImplementationType;
        if (!model.HasBaseResolver || model.ServiceInjections.Count != 0 || model.ResourceInjections.Count != 0) {
            sb.Append(pad).Append(access).AppendLine(" void ResolveExternalDependencies() {");
            if (model.HasBaseResolver) sb.Append(body).AppendLine("base.ResolveExternalDependencies();");
            foreach (var service in model.ServiceInjections) AppendExternal(sb, service, "Service", owner, body);
            foreach (var resource in model.ResourceInjections) AppendExternal(sb, resource, "Resource", owner, body);
            sb.Append(pad).AppendLine("}");
            sb.AppendLine();
        }
        if (model.HasBaseConnector && model.BehaviorInjections.Count == 0) return;
        sb.Append(pad).Append(access).Append(" void ConnectBehaviors(").Append(GeneratedTypeNames.BehaviorGraph).AppendLine(" graph) {");
        if (model.HasBaseConnector) sb.Append(body).AppendLine("base.ConnectBehaviors(graph);");
        foreach (var dep in model.BehaviorInjections)
            sb.Append(body).Append(dep.FieldName).Append(" = ").Append(Accessor(dep)).AppendLine(";");
        sb.Append(pad).AppendLine("}");
    }

    private static void AppendExternal(StringBuilder sb, ExternalInjectionFieldModel field, string source, string owner, string pad) {
        var accessor = "Get" + (field.IsNullable ? "" : "Required") + source;
        sb.Append(pad).Append(field.FieldName).Append(" = Binding.").Append(accessor)
            .Append('<').Append(field.TypeName).Append(">(typeof(").Append(owner).Append("), nameof(").Append(field.FieldName).AppendLine("));");
    }

    private static string Accessor(BehaviorInjectionFieldModel dep) => dep.Cardinality switch {
        DependencyCardinalityModel.One => $"graph.GetBehavior<{dep.ContractTypeName}>()",
        DependencyCardinalityModel.Optional => $"graph.TryGetBehavior<{dep.ContractTypeName}>()",
        DependencyCardinalityModel.Many => dep.IsArray
            ? $"{GeneratedTypeNames.EnumerableToArray}(graph.GetBehaviors<{dep.ContractTypeName}>())"
            : $"graph.GetBehaviors<{dep.ContractTypeName}>()",
        _ => $"graph.GetBehavior<{dep.ContractTypeName}>()"
    };
}
