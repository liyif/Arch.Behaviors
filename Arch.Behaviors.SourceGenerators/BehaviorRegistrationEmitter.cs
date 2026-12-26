using System.Text;

namespace Arch.Behaviors.SourceGenerators;

/// <summary>
/// Emits a [ModuleInitializer] method that registers this impl's <c>Descriptor</c> with the runtime
/// <c>BehaviorCatalog</c> at assembly-load time, so consumers do not have to wire
/// <c>BehaviorCatalog.Register</c> calls by hand.
/// </summary>
internal static class BehaviorRegistrationEmitter {

    /// <summary>Appends the module-initializer registration method, indented by <paramref name="indent"/> (in units of 4 spaces).</summary>
    public static void Append(StringBuilder sb, BehaviorDeclarationModel model, int indent) {
        var pad = new string(' ', indent * 4);
        var pad1 = new string(' ', (indent + 1) * 4);

        sb.Append(pad).Append('[').Append(GeneratedTypeNames.ModuleInitializerAttribute).AppendLine("]");
        sb.Append(pad).Append("internal static void RegisterBehaviorDescriptor_").Append(model.ClassName.Substring(1)).AppendLine("() {");
        if (model.Groups.Count == 0)
            sb.Append(pad1).Append(GeneratedTypeNames.BehaviorCatalog).AppendLine(".Register(Descriptor);");
        foreach (var group in model.Groups)
            sb.Append(pad1).Append(GeneratedTypeNames.BehaviorCatalog).Append('<').Append(group).AppendLine(">.Register(Descriptor);");
        sb.Append(pad).AppendLine("}");
    }
}
