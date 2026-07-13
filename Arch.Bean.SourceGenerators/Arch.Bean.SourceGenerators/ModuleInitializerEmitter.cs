using System.Text;

namespace Arch.Bean.SourceGenerators;

/// <summary>
/// Emits a [ModuleInitializer] method that registers this impl's <c>Metadata</c> with the runtime
/// <c>BeanRegistry</c> at assembly-load time, so consumers do not have to wire
/// <c>BeanRegistry.RegisterBeanImpl</c> calls by hand.
/// </summary>
internal static class ModuleInitializerEmitter {

    /// <summary>Appends the module-initializer registration method, indented by <paramref name="indent"/> (in units of 4 spaces).</summary>
    public static void Append(StringBuilder sb, BeanModel model, int indent) {
        var pad = new string(' ', indent * 4);
        var pad1 = new string(' ', (indent + 1) * 4);

        sb.Append(pad).Append('[').Append(TypeNames.ModuleInitializerAttribute).AppendLine("]");
        sb.Append(pad).Append("internal static void InitializeArchBeanMetadata() {");
        sb.Append(pad1).Append(TypeNames.BeanRegistry).AppendLine(".RegisterBeanImpl(Metadata);");
        sb.Append(pad).AppendLine("}");
    }
}