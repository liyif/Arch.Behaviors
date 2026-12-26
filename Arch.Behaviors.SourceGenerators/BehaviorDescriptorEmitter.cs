using System.Text;

namespace Arch.Behaviors.SourceGenerators;

/// <summary>
/// Emits the <c>public static BehaviorDescriptor Descriptor => new() { ... }</c> property for a behavior impl.
/// This is the projection half of the generator: every value here comes straight from the
/// value-equatable <see cref="BehaviorDeclarationModel"/>, with no further semantic queries.
/// </summary>
internal static class BehaviorDescriptorEmitter {

    /// <summary>Appends the Descriptor property, indented by <paramref name="indent"/> (in units of 4 spaces).</summary>
    public static void Append(StringBuilder sb, BehaviorDeclarationModel model, int indent) {
        if (!model.IsSealed) AppendDeclaration(sb, model, indent, template: true);
        if (!model.IsAbstract) AppendDeclaration(sb, model, indent, template: false);
    }

    private static void AppendDeclaration(StringBuilder sb, BehaviorDeclarationModel model, int indent, bool template) {
        var pad = new string(' ', indent * 4);
        var pad1 = new string(' ', (indent + 1) * 4);
        var pad2 = new string(' ', (indent + 2) * 4);
        var pad3 = new string(' ', (indent + 3) * 4);

        var implementationTypeName = model.ImplementationType;

        if (template) {
            sb.Append(pad).Append("public static ").Append(model.BaseTemplateType is null ? "" : "new ")
                .Append("global::Arch.Behaviors.BehaviorTemplateDescriptor Template { get; } = global::Arch.Behaviors.BehaviorTemplateDescriptor.Create(new global::Arch.Behaviors.BehaviorTemplateDeclaration {")
                .AppendLine();
            sb.Append(pad1).AppendLine("SchemaVersion = 2,");
        }
        else {
            sb.Append(pad).Append(model.InheritsDescriptor ? "public static new " : "public static ")
                .Append(GeneratedTypeNames.BehaviorDescriptor).Append(" Descriptor => ");
            if (model.BaseTemplateType is not null)
                sb.Append("global::Arch.Behaviors.BehaviorTemplateDescriptor.Apply(").Append(model.BaseTemplateType).Append(".Template, ");
            sb.Append("new ").Append(GeneratedTypeNames.BehaviorDescriptor).AppendLine(" {");
            sb.Append(pad1).AppendLine("SchemaVersion = 5,");
            sb.Append(pad1).Append("Factory = ctx => new ").Append(implementationTypeName).AppendLine("(ctx),");
        }
        sb.Append(pad1).Append("Type = typeof(").Append(implementationTypeName).AppendLine("),");

        // RequiredComponents / ExcludedComponents: component registered types.
        AppendRegisteredTypes(sb, "RequiredComponents", model.RequiredComponents, isContract: false, pad1, pad2);
        AppendRegisteredTypes(sb, "ExcludedComponents", model.ExcludedComponents, isContract: false, pad1, pad2);

        sb.Append(pad1).Append("Priority = ").Append(model.Priority).AppendLine(",");

        // Contracts: behavior registered types.
        AppendRegisteredTypes(sb, "Contracts", model.Contracts, isContract: true, pad1, pad2);

        // BehaviorDependencies: one BehaviorDependency per [FromBehavior] field.
        if (model.BehaviorInjections.Count == 0) {
            sb.Append(pad1).Append("BehaviorDependencies = global::System.Array.Empty<").Append(GeneratedTypeNames.BehaviorDependency).AppendLine(">(),");
        }
        else {
            sb.Append(pad1).AppendLine("BehaviorDependencies = new[] {");
            for (var i = 0; i < model.BehaviorInjections.Count; i++) {
                var dep = model.BehaviorInjections[i];
                var trailing = i == model.BehaviorInjections.Count - 1 ? "" : ",";
                sb.Append(pad2).Append("new ").Append(GeneratedTypeNames.BehaviorDependency).AppendLine(" {");
                sb.Append(pad3).Append("FieldName = nameof(").Append(dep.FieldName).AppendLine("),");
                sb.Append(pad3).Append("DeclaringType = typeof(").Append(implementationTypeName).AppendLine("),");
                sb.Append(pad3).Append("InterfaceType = ").Append(GeneratedTypeNames.RegisteredType)
                    .Append(".FromContract<").Append(dep.ContractTypeName).AppendLine(">(),");
                sb.Append(pad3).Append("Cardinality = ").Append(GeneratedTypeNames.DependencyCardinality).Append('.')
                    .Append(CardinalityName(dep.Cardinality)).AppendLine(",");
                sb.Append(pad3).Append("RequireAll = ").Append(dep.RequireAll ? "true" : "false").AppendLine();
                sb.Append(pad2).Append('}').AppendLine(trailing);
            }
            sb.Append(pad1).AppendLine("},");
        }

        if (model.ServiceInjections.Count != 0 || model.ResourceInjections.Count != 0) {
            sb.Append(pad1).AppendLine("ExternalDependencies = new[] {");
            foreach (var service in model.ServiceInjections)
                AppendExternal(sb, service, "Service", implementationTypeName, pad2, pad3);
            foreach (var resource in model.ResourceInjections)
                AppendExternal(sb, resource, "Resource", implementationTypeName, pad2, pad3);
            sb.Append(pad1).AppendLine("},");
        }

        // ComponentDependencies: one ComponentDependency per [FromComponent] field.
        if (model.ComponentBindings.Count == 0) {
            sb.Append(pad1).Append("ComponentDependencies = global::System.Array.Empty<").Append(GeneratedTypeNames.ComponentDependency).AppendLine(">()");
        }
        else {
            sb.Append(pad1).AppendLine("ComponentDependencies = new[] {");
            for (var i = 0; i < model.ComponentBindings.Count; i++) {
                var comp = model.ComponentBindings[i];
                var trailing = i == model.ComponentBindings.Count - 1 ? "" : ",";
                sb.Append(pad2).Append("new ").Append(GeneratedTypeNames.ComponentDependency).AppendLine(" {");
                sb.Append(pad3).Append("FieldName = nameof(").Append(comp.FieldName).AppendLine("),");
                sb.Append(pad3).Append("DeclaringType = typeof(").Append(implementationTypeName).AppendLine("),");
                sb.Append(pad3).Append("ComponentType = ").Append(GeneratedTypeNames.RegisteredType)
                    .Append(".FromComponent<").Append(comp.ComponentTypeName).AppendLine(">()");
                sb.Append(pad2).Append('}').AppendLine(trailing);
            }
            sb.Append(pad1).AppendLine("}");
        }

        sb.Append(pad).Append('}');
        if (template) {
            if (model.BaseTemplateType is not null) sb.Append(", ").Append(model.BaseTemplateType).Append(".Template");
            sb.Append(')');
        }
        else if (model.BaseTemplateType is not null) sb.Append(')');
        sb.AppendLine(";");
    }

    /// <summary>
    /// Use array initializers and Array.Empty so generated descriptors compile with C# 10.
    /// </summary>
    private static void AppendRegisteredTypes(
        StringBuilder sb,
        string propertyName,
        EquatableArray<string> typeNames,
        bool isContract,
        string pad1,
        string pad2) {
        if (typeNames.Count == 0) {
            sb.Append(pad1).Append(propertyName).Append(" = global::System.Array.Empty<").Append(GeneratedTypeNames.RegisteredType).AppendLine(">(),");
            return;
        }

        var factory = isContract ? "FromContract" : "FromComponent";
        sb.Append(pad1).Append(propertyName).AppendLine(" = new[] {");
        for (var i = 0; i < typeNames.Count; i++) {
            var trailing = i == typeNames.Count - 1 ? "" : ",";
            sb.Append(pad2).Append(GeneratedTypeNames.RegisteredType).Append('.').Append(factory)
                .Append('<').Append(typeNames[i]).Append(">()").AppendLine(trailing);
        }
        sb.Append(pad1).AppendLine("},");
    }

    private static void AppendExternal(StringBuilder sb, ExternalInjectionFieldModel field, string source,
        string owner, string pad, string fieldPad) {
        sb.Append(pad).Append("new ").Append(GeneratedTypeNames.ExternalDependency).AppendLine(" {");
        sb.Append(fieldPad).Append("FieldName = nameof(").Append(field.FieldName).AppendLine("),");
        sb.Append(fieldPad).Append("DeclaringType = typeof(").Append(owner).AppendLine("),");
        sb.Append(fieldPad).Append("DependencyType = typeof(").Append(field.TypeName).AppendLine("),");
        sb.Append(fieldPad).Append("Source = ").Append(GeneratedTypeNames.DependencySource).Append('.').Append(source).AppendLine(",");
        sb.Append(fieldPad).Append("IsOptional = ").Append(field.IsNullable ? "true" : "false").AppendLine();
        sb.Append(pad).AppendLine("},");
    }

    private static string CardinalityName(DependencyCardinalityModel c) => c switch {
        DependencyCardinalityModel.One => "One",
        DependencyCardinalityModel.Optional => "Optional",
        DependencyCardinalityModel.Many => "Many",
        _ => "One"
    };
}
