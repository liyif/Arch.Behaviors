using System.Text;

namespace Arch.Behaviors.SourceGenerators;

/// <summary>External resolution is completed before generated behavior reference assignments.</summary>
internal static class DependencyInjectionEmitter {
    public static void Append(StringBuilder sb, BehaviorDeclarationModel model, int indent) {
        var pad = new string(' ', indent * 4);
        var body = pad + "    ";
        var owner = model.QualifiedName + model.TypeArguments;
        sb.Append(pad).Append(model.MethodPrefix).AppendLine("ResolveExternalDependencies() {");
        if (model.BaseTemplateType is not null) sb.Append(body).AppendLine("base.ResolveExternalDependencies();");
        foreach (var service in model.ServiceInjections) AppendExternal(sb, service, "Service", owner, body);
        foreach (var resource in model.ResourceInjections) AppendExternal(sb, resource, "Resource", owner, body);
        sb.Append(pad).AppendLine("}");
        sb.AppendLine();
        sb.Append(pad).Append(model.MethodPrefix).Append("ConnectBehaviors(").Append(GeneratedTypeNames.BehaviorGraph).AppendLine(" graph) {");
        if (model.BaseTemplateType is not null) sb.Append(body).AppendLine("base.ConnectBehaviors(graph);");
        foreach (var dep in model.BehaviorInjections) {
            if (dep.ParameterIndex < 0)
                sb.Append(body).Append("this.").Append(dep.FieldName).Append(" = ").Append(Accessor(dep)).AppendLine(";");
            else AppendParameter(sb, model, dep, body, false);
        }
        sb.Append(pad).AppendLine("}");
        if (!model.IsGeneric) return;
        sb.Append(pad).Append("void global::Arch.Behaviors.IBehaviorValueConsumer.ConnectValues(")
            .Append(GeneratedTypeNames.BehaviorGraph).AppendLine(" graph) {");
        foreach (var dep in model.BehaviorInjections)
            if (dep.ParameterIndex >= 0) AppendParameter(sb, model, dep, body, true);
        sb.Append(pad).AppendLine("}");
    }

    private static void AppendParameter(StringBuilder sb, BehaviorDeclarationModel model,
        BehaviorInjectionFieldModel dep, string pad, bool values) {
        if (dep.NullableValue && !values) return;
        var parameter = model.Parameters[dep.ParameterIndex];
        sb.Append(pad);
        if (!dep.NullableValue)
            sb.Append(values ? "if (typeof(" : "if (!typeof(").Append(parameter).Append(").IsValueType) ");
        sb.Append("this.").Append(dep.FieldName).Append(" = (").Append(parameter)
            .Append(dep.Cardinality == DependencyCardinalityModel.Optional ? "?)" : ")")
            .Append(Accessor(dep)).AppendLine(";");
    }

    private static void AppendExternal(StringBuilder sb, ExternalInjectionFieldModel field, string source, string owner, string pad) {
        var accessor = "Get" + (field.IsNullable ? "" : "Required") + source;
        sb.Append(pad).Append("this.").Append(field.FieldName).Append(" = Binding.").Append(accessor)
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
