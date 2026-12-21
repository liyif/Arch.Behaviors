# Behavior correctness repairs

Scope: follow-up bug fixes after the naming migration at `292e3fd`. The user requested that bug fixing proceed in the real Arch.Behaviors repository. This change addresses reproduced correctness failures; it does not redesign resources, add implementation class inheritance, or claim thread safety.

This is the historical correctness baseline. The full DI strategy intentionally supersedes the old unchecked single-value lookup and ForEach-skip policies, and adds resources, ownership and implementation templates. Current rules and acceptance evidence are in [di-migration.zh-CN.md](di-migration.zh-CN.md); entity safety regressions below remain in force. The copied/inactive lease guarantees were superseded on 2026-10-23 by the [performance contract](hot-path-contract.zh-CN.md): generation guards are removed and callers must not use or dispose any copy after return.

## Historical acceptance criteria

| Area | Required behavior |
|---|---|
| Ambiguity | Pool, graph and lease agree that tied top candidates are not unique. ForEach skips them. Many still returns both; priority-selected unique implementations still visit every entity. |
| Checked contract IDs | Negative IDs, int.MinValue and int.MaxValue return false/null/empty on checked queries, without corrupting a valid binding. Single-value unchecked lookup keeps its existing availability precondition. |
| Copied leases | Returning the original and its copy, before or after graph reuse, cannot enqueue one graph twice or release a later borrow. Concurrent outstanding borrows remain bound to their respective entities. |
| Inactive leases | Returned/default/stale copies reject all eight query/movement entry points with ObjectDisposedException. Dispose is idempotent and default-safe. |
| Archetype binding | MoveTo rejects another archetype with ArgumentException before altering the current binding. A new Borrow for the target archetype succeeds. |
| Entity identity | Borrow and MoveTo reject foreign-world entities and destroyed handles after their IDs have been reused; the still-live lease and replacement entity remain correct. |
| Exception cleanup | If a PoolExhausted callback changes the target archetype after renting begins, rejected Borrow returns the graph to the original pool. The next same-pool borrow does not unnecessarily exhaust the pool again. |
| Catalog membership | One Runtime uses the same descriptor membership for old and newly encountered archetypes. Late registration is visible to a newly created Runtime. Descriptor objects are not deep-frozen. |
| Interface inheritance | A child implementation is available through its parent contract and satisfies mandatory parent-contract injection. All diamond contracts resolve to the same object, with a single parent entry. IBehavior itself is not registered as a business contract. |

## Reproduction and fixes

Every main defect was reproduced before its corresponding repair with a focused dotnet test filter. The common invocation is:

```bash
dotnet test Arch.Behaviors.Tests/Arch.Behaviors.Tests.csproj --no-restore --filter FullyQualifiedName~<test_name>
```

Observed red signals:

- `Tied_candidates_are_not_unique`: lease returned false, pool incorrectly returned true.
- `Checked_queries_treat_invalid_contract_ids`: negative IDs threw IndexOutOfRangeException.
- `Disposing_a_copy_cannot_return`: a live borrow expected value 11 but read another entity's 22, both when the copy was returned before reuse and after reuse.
- `MoveTo_rejects_another_archetype`: no ArgumentException was raised for another archetype.
- `Borrow_and_MoveTo_reject_entities_from_another_world`: neither entry point rejected the foreign handle.
- `Borrow_and_MoveTo_reject_stale_entity_handles`: neither entry point rejected a destroyed/reused handle.
- `Failed_Borrow_returns_its_graph`: without cleanup the next rent raised the exhaustion count from 1 to 2. Restoring the cleanup made it pass.
- `Existing_runtime_uses_one_registration_snapshot`: a later archetype had 2 probe providers while the first had 1.
- `Parent_contract_is_resolved_and_injected`: the mandatory parent consumer was wrongly excluded.

Repairs are localized to uniqueness/range checks, graph lease generation, entity validation and failed-borrow cleanup, Runtime membership copying, and transitive contract extraction. The graph generation adds no per-rent heap allocation. Tests assert public behavior rather than internal generation/table state. A non-parallel test collection isolates the intentional global-catalog mutation.

## Deliberate limits

- Escaped behavior or raw graph references cannot be associated with a previous generation once the same object is reused. Lease access guards do not make those references safe to retain.
- BindChunk and MoveToIndex remain low-level operations; structural world changes while bindings are in use are not made safe by these fixes.
- One dependencies still require provider availability. The policy for tied single-value winners is unchanged; use the uniqueness query, priority, or Many as appropriate.
- Catalog membership is snapshotted; mutable descriptor contents and concurrent registration/runtime creation remain outside the guarantees.
- Interface inheritance is repaired; implementation class inheritance, inherited fields and their constructor/binding/injection chains are still unsupported.
- GetBehaviors caching and performance tuning are separate work.

## Verification status

Verified against repair commit `6a89251` on `fix/behavior-correctness`. All acceptance criteria above have passing public-behavior regression cases in `Arch.Behaviors.Tests/Runtime/BehaviorCorrectnessTests.cs`.

| Check | Evidence and result |
|---|---|
| Solution | `dotnet build Arch.Behaviors.sln --no-restore` succeeded, including runtime net6.0/net8.0/net10.0 and the netstandard2.0 generator. The existing TestTile.X CS0649 warning remains. |
| Full suite | `dotnet test Arch.Behaviors.sln --no-restore --logger "trx;LogFileName=correctness.trx" --results-directory /tmp/arch-behaviors-bugfix/results` passed 53/53, zero failures and zero skipped: 33 original cases plus 20 correctness regression cases. The TRX counters and all 53 individual outcomes were inspected. |
| Runnable sample | The built net10.0 sample executed successfully. Its business output is the baseline for the package-consumer comparisons below. |
| Packages | Release pack succeeded for both Arch.Behaviors and Arch.Behaviors.SourceGenerators, including both symbol packages. Runtime contains all three lib TFMs, one analyzer DLL and build/Arch.Behaviors.props; standalone generator contains one analyzer DLL and no runtime lib DLL. Both symbol archives contain their PDBs. |
| Runtime package consumer | An independent project references only Arch.Behaviors 0.2.0-alpha1. It builds for net6.0/net8.0/net10.0; net8.0 and net10.0 both execute successfully. |
| Standalone generator consumer | A separate project references the runtime project plus the packaged Arch.Behaviors.SourceGenerators 0.2.0-alpha1. It builds for net6.0/net8.0/net10.0; net8.0 and net10.0 both execute successfully. |
| Consumer behavior | All four executions assert exactly-once descriptor registration, mandatory parent-contract injection, parent/child identity, marker exclusion, and isolation of simultaneously borrowed entities after disposing a copied lease. Each retains the complete sample business output and the same ambiguity event. |
| Artifact identity | Both consumers restore through an isolated cache. Cached nupkg SHA-256 values match the freshly packed files; packaged runtime/analyzer DLL bytes match the Release build outputs. |

Only net8.0 and net10.0 runtimes are installed; net6.0 was compile-checked, not executed. net6.0 consumer builds produce the SDK's existing end-of-support warning.

Consumer probes intentionally borrow the player before the sample's first heading, so the one-time ambiguity event appears earlier. Comparisons check the complete non-event output in order and separately compare the event, normalizing only process-local interface IDs and signature hash codes. No business values, implementation names, entity identities or component signatures are excluded.

The local evidence directory is `/tmp/arch-behaviors-bugfix/`: `results/correctness.trx`, `results/verification.json`, all five stdout captures, the two consumer projects, isolated cache and four package archives. These are session artifacts; the permanent acceptance criteria and regression tests are committed in this repository.

### Standards

Reviewed the complete `292e3fd...6a89251` change against AGENTS.md. **0 explicit standard violations; 0 judgment-based smells.** Ownership validation is centralized, runtime style and hot-path lookup conventions are retained, and tests exercise generated implementations with real Worlds. The global-catalog mutation case is isolated from parallel tests.

### Spec

Reviewed the same change against every acceptance criterion in this document. **0 material findings.** All eight lease entry points validate ownership; failed binding returns the graph; entity/archetype checks precede rebinding; parent contracts are expanded and deduplicated. The deliberate limits above remain unchanged.

**Total review findings: 0.** No required repairs or verification checks remain for this scoped correctness change.
