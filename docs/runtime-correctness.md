# Behavior correctness repairs

Scope: follow-up bug fixes after the naming migration at `292e3fd`. The user requested that bug fixing proceed in the real Arch.Behaviors repository. This change addresses reproduced correctness failures; it does not redesign resources, add implementation class inheritance, or claim thread safety.

## Acceptance criteria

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

The 20 focused regression cases pass. Full-solution, full-suite, package-consumer and review checks are recorded below when completed.
