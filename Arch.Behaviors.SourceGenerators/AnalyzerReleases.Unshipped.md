; Unshipped analyzer release

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
ARCHBEHAVIOR001 | Arch.Behaviors | Error | Behavior class must be declared `partial` so generated members can be merged in.
ARCHBEHAVIOR002 | Arch.Behaviors | Error | Behavior class must derive from `BehaviorBase`.
ARCHBEHAVIOR003 | Arch.Behaviors | Error | Behavior must be sealed or an abstract template; static is invalid.
ARCHBEHAVIOR004 | Arch.Behaviors | Error | Behavior class must implement at least one `IBehavior`-derived interface.
ARCHBEHAVIOR005 | Arch.Behaviors | Error | `[FromComponent]` field must be of type `Arch.Behaviors.ComponentRef<T>`.
ARCHBEHAVIOR006 | Arch.Behaviors | Error | `[FromBehavior]` field must target an `IBehavior`-derived interface — `TI`, `TI?`, `IReadOnlyList<TI>`, `IEnumerable<TI>`, or `TI[]`.
ARCHBEHAVIOR007 | Arch.Behaviors | Error | `[RequiresComponent]`/`[ExcludesComponent]` accept ECS component types only; passing a behavior interface is a diagnostic.

ARCHBEHAVIOR008 | Arch.Behaviors | Error | Injected field must be writable.
ARCHBEHAVIOR009 | Arch.Behaviors | Error | Injected field has multiple sources.
ARCHBEHAVIOR010 | Arch.Behaviors | Error | Unsupported behavior declaration.
ARCHBEHAVIOR011 | Arch.Behaviors | Error | External dependency cannot be a behavior.
ARCHBEHAVIOR012 | Arch.Behaviors | Error | Binding constructor is generated.
ARCHBEHAVIOR013 | Arch.Behaviors | Error | Component conditions conflict.

ARCHBEHAVIOR014 | Arch.Behaviors | Error | Base must be a compatible generated abstract template with schema 2 metadata.
ARCHBEHAVIOR015 | Arch.Behaviors | Error | RequireAll requires a behavior collection.
ARCHBEHAVIOR016 | Arch.Behaviors | Error | Group membership requires a concrete behavior.

ARCHBEHAVIOR017 | Arch.Behaviors | Error | Type parameters bind a single closed business interface.
ARCHBEHAVIOR018 | Arch.Behaviors | Error | Behavior structs cannot own disposable resources.

### Removed Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
ARCHBEAN001 | Arch.Bean | Error | Renamed to ARCHBEHAVIOR001.
ARCHBEAN002 | Arch.Bean | Error | Renamed to ARCHBEHAVIOR002.
ARCHBEAN003 | Arch.Bean | Error | Renamed to ARCHBEHAVIOR003.
ARCHBEAN004 | Arch.Bean | Error | Renamed to ARCHBEHAVIOR004.
ARCHBEAN005 | Arch.Bean | Error | Renamed to ARCHBEHAVIOR005.
ARCHBEAN006 | Arch.Bean | Error | Renamed to ARCHBEHAVIOR006.
ARCHBEAN007 | Arch.Bean | Error | Renamed to ARCHBEHAVIOR007.
