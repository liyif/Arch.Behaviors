; Shipped analyzer releases
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

## Release 0.1.0

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
ARCHBEAN001 | Arch.Bean | Error | Bean class must be declared `partial` so generated members can be merged in.
ARCHBEAN002 | Arch.Bean | Error | Bean class must derive from `BeanBase`.
ARCHBEAN003 | Arch.Bean | Error | Bean class must be concrete (not `abstract` / `static`).
ARCHBEAN004 | Arch.Bean | Error | Bean class must implement at least one `IBean`-derived interface.
ARCHBEAN005 | Arch.Bean | Error | `[Component]` field must be of type `Arch.Bean.Ref<T>`.
ARCHBEAN006 | Arch.Bean | Error | `[Autowired]` field must target an `IBean`-derived interface — `TI`, `TI?`, `IReadOnlyList<TI>`, `IEnumerable<TI>`, or `TI[]`.
ARCHBEAN007 | Arch.Bean | Error | `[Require]`/`[Except]` accept ECS component types only; passing a bean interface is a diagnostic.