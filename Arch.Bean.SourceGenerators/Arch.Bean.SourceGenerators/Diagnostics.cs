
using System;
using Microsoft.CodeAnalysis;

namespace Arch.Bean.SourceGenerators;

internal static class Diagnostics {
    private const string Category = "Arch.Bean";

    public static readonly DiagnosticDescriptor NotPartial = new(
        "ARCHBEAN001", "Bean class must be partial",
        "[Bean] class '{0}' must be declared partial so generated members can be merged in",
        Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor NotBeanBase = new(
        "ARCHBEAN002", "Bean class must derive from BeanBase",
        "[Bean] class '{0}' must derive from BeanBase",
        Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor AbstractOrStatic = new(
        "ARCHBEAN003", "Bean class must be concrete",
        "[Bean] class '{0}' must not be abstract or static",
        Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor NoBeanInterface = new(
        "ARCHBEAN004", "Bean class implements no bean interface",
        "[Bean] class '{0}' does not implement any IBean-derived interface, so it cannot be registered",
        Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor ComponentFieldNotRef = new(
        "ARCHBEAN005", "Component field must be Ref<T>",
        "[Component] field '{0}' must be of type Arch.Bean.Ref<T>",
        Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor AutowiredNotBean = new(
        "ARCHBEAN006", "Autowired field must target a bean interface",
        "[Autowired] field '{0}' must target an IBean-derived interface (optionally nullable or a collection of one)",
        Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor RequireExceptNotComponent = new(
        "ARCHBEAN007", "Require/Except must reference a component",
        "'{0}' is not a component type; [Require] and [Except] accept component types only",
        Category, DiagnosticSeverity.Error, true);

    public static DiagnosticDescriptor ById(string id) => id switch {
        "ARCHBEAN001" => NotPartial,
        "ARCHBEAN002" => NotBeanBase,
        "ARCHBEAN003" => AbstractOrStatic,
        "ARCHBEAN004" => NoBeanInterface,
        "ARCHBEAN005" => ComponentFieldNotRef,
        "ARCHBEAN006" => AutowiredNotBean,
        "ARCHBEAN007" => RequireExceptNotComponent,
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
    };
}
