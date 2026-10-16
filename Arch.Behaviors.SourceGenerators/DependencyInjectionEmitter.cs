using System.Text;

namespace Arch.Behaviors.SourceGenerators;

/// <summary>
/// Emits the <c>InjectDependencies(BehaviorGraph)</c> override. One assignment per [FromBehavior] field, dispatched by
/// cardinality: One → GetBehavior&lt;T&gt;, Optional → TryGetBehavior&lt;T&gt;, Many → GetBehaviors&lt;T&gt;
/// (wrapped in Enumerable.ToArray when the field is an array).
/// </summary>
internal static class DependencyInjectionEmitter {

    public static void Append(StringBuilder sb, BehaviorDeclarationModel model, int indent) {
        var pad = new string(' ', indent * 4);
        var pad1 = new string(' ', (indent + 1) * 4);

        var wireAccess = model.SameAssemblyAsBehaviorBase ? "protected internal override" : "protected override";
        sb.Append(pad).Append(wireAccess).Append(" void InjectDependencies(")
            .Append(GeneratedTypeNames.BehaviorGraph).AppendLine(" graph) {");

        if (model.BaseTemplateType is not null) sb.Append(pad1).AppendLine("base.InjectDependencies(graph);");

        var owner = model.Namespace.Length == 0 ? $"global::{model.ClassName}" : $"global::{model.Namespace}.{model.ClassName}";
        var empty = model.BehaviorInjections.Count == 0 && model.ResourceInjections.Count == 0 && model.ServiceInjections.Count == 0;
        if (empty) {
            sb.Append(pad1).AppendLine("// No behavior, resource or service fields on this impl.");
        }
        else {
            foreach (var dep in model.BehaviorInjections)
                sb.Append(pad1).Append(dep.FieldName).Append(" = ")
                    .Append(Accessor(dep)).AppendLine(";");

            foreach (var service in model.ServiceInjections) {
                var accessor = service.IsNullable ? "GetService" : "GetRequiredService";
                sb.Append(pad1).Append(service.FieldName).Append(" = Binding.").Append(accessor)
                    .Append('<').Append(service.TypeName).Append(">(typeof(").Append(owner).Append("), nameof(").Append(service.FieldName).AppendLine("));");
            }

            foreach (var res in model.ResourceInjections) {
                var accessor = res.IsNullable ? "GetResource" : "GetRequiredResource";
                sb.Append(pad1).Append(res.FieldName).Append(" = Binding.").Append(accessor).Append('<')
                    .Append(res.TypeName).Append(">(typeof(").Append(owner).Append("), nameof(").Append(res.FieldName).AppendLine("));");
            }
        }

        sb.Append(pad).AppendLine("}");
    }

    private static string Accessor(BehaviorInjectionFieldModel dep) => dep.Cardinality switch {
        DependencyCardinalityModel.One      => $"graph.GetBehavior<{dep.ContractTypeName}>()",
        DependencyCardinalityModel.Optional => $"graph.TryGetBehavior<{dep.ContractTypeName}>()",
        DependencyCardinalityModel.Many => dep.IsArray
            ? $"{GeneratedTypeNames.EnumerableToArray}(graph.GetBehaviors<{dep.ContractTypeName}>())"
            : $"graph.GetBehaviors<{dep.ContractTypeName}>()",
        _                    => $"graph.GetBehavior<{dep.ContractTypeName}>()"
    };
}
