# Changelog

## 0.3.0-beta1

- Fixed entity borrowing and movement with Arch 3.1 and 3.2 while retaining the Arch 2.1 minimum.
- Added [ParallelForEach](README.md#parallel-traversal) for independent synchronous callbacks. Callers are responsible for thread safety of external dependencies.
- Added [struct implementations and generic dependencies](docs/generic-behaviors.zh-CN.md). The runtime specializes concrete implementations per archetype.

### Upgrading from alpha5

- Rebuild applications and behavior libraries with matching beta packages. The runtime includes the generator. Descriptor schema advances to 6. Template schema remains 2. Custom factories now return `IBehaviorInstance`. `BehaviorGraph.Behaviors` exposes `IReadOnlyList<IBehavior>`.
- Register `BehaviorRuntime` or `BehaviorRuntime<TGroup>` with ordinary DI lifetimes. Replace the experimental `AddBehaviors` and behavior-scope helpers with container registrations and a normal scope. Singleton runtimes use the root provider. Perform shutdown work that needs external services while those services are alive.
- Use `new BehaviorRuntime(world, options: new() { InitialPoolSize = 8 })` to retain the previous prewarm count. Synchronous pools now start with one graph. Optional argument defaults are embedded by C# callers, so recompile even if the call site is unchanged.
- For explicit lists, use `new BehaviorRuntime(world, descriptors: list, resources: map)`. The list now precedes resources and takes `IReadOnlyList<BehaviorDescriptor>`. Pass deferred sequences via `BehaviorOptions.Descriptors`. An empty sequence deliberately disables automatic registration.
- Apply `[BehaviorGroup<TGroup>]` to select typed catalogs. Each runtime owns its own plans, graph pools and behavior instances. Catalog membership is exposed through a read-only view. Use `Register` at startup.
- The graph creates its own `BehaviorBindingContext`. Use `BehaviorBase.Binding` or the factory argument. Binding, graph and pool types are sealed.
- Entity and archetype ownership, liveness and `MoveTo` archetype compatibility are now caller responsibilities. Borrow a new lease when switching archetypes.
- Lease copies share one borrow. Generation and per-read binding checks have been removed. Return one copy once and discard all copies. See [lifetime rules](README.md#lifetime-and-access-rules).
