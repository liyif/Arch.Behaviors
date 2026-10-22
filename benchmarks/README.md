# Behavior runtime benchmarks

Run from the repository root with Python 3.12+ and a .NET 10 SDK. The harness uses ordinary ProjectReference dependencies and real generated declarations; no absolute binary paths, prebuilt test assemblies, test framework, or global behavior registrations are required.

```sh
python3 benchmarks/run.py --ref 0d651ea --tiering off --output benchmarks/results/baseline-tier0.jsonl
python3 benchmarks/run.py --tiering off --output benchmarks/results/optimized-tier0.jsonl
python3 benchmarks/run.py --tiering default --output benchmarks/results/optimized-default.jsonl
python3 benchmarks/compare.py benchmarks/results/baseline-tier0.jsonl benchmarks/results/optimized-tier0.jsonl
```

`--ref` extracts tracked runtime/generator sources to a temporary directory and copies the **current harness source** into that snapshot. It does not change the checkout. Both paths build Release, then execute the compiled harness. Run baseline/candidate sequentially while other CPU-intensive work is idle. `--suite hot|cold|memory|all` limits a family; `--filter text` selects timing scenario names. Filtered-out fixtures are still set up for validation, so process duration is not a benchmark result.

JSONL contains environment, source SHA-256 fingerprints (runtime, generator, harness), all five timing/allocation samples, medians and range, and memory observations. Default-tiering results are separate; each scenario warms for at least 250 ms as well as its minimum operation count to allow background JIT promotion. Actual warmup counts are recorded per row. This reduces startup bias but does not prove every method has reached its final JIT tier. The comparer refuses different harness/generator hashes, environment or sampling settings. Nanosecond timings are machine-specific and are never unit-test assertions.

## Coverage and controls

- Healthy borrowing: 1/8/128/1024 idle graphs. Ordinary and capability borrowing: 1/32/128/512 archetypes.
- Mixed health: one Ready graph among degraded entries, capability held by another lease (Busy), and all graphs unavailable. Returning the sole Ready graph puts it at the queue tail after the first successful borrow; these are **steady tail** measurements. First-call head/middle/tail selection and preservation of remaining queue order are separate public-interface regressions in `BehaviorOptimizationTests`.
- Traversal: one entity per archetype, fixed 4096 total entities with changing archetype count, fixed archetype count with 1/4096/32768 entities, and 1/4/16 component-binding behaviors. The same scene uses both static and reused capturing delegates; creation of a delegate at each user call is deliberately excluded.
- Composite traversal: two template layers, two component fields, service/resource injection, One, Optional, Many and RequireAll. Its direct Arch control performs exactly the same Value/Auxiliary writes; the harness asserts write totals after each timed batch.
- Cold operations include World/Runtime setup and disposal: Explain, first pool/preparation/collection access, async-only preparation/cleanup, successful/unsuccessful repair and rejected-candidate cleanup. These measure end-to-end costs, not just the named method in isolation. Warm query work must not increase factory/provider counters.
- Memory uses a warmed single-behavior scene, Prepare(0) before the baseline, controlled full GC, graph creation/disposal counts, and a nested-borrow expansion peak. Retained heap differences are process-wide estimates; small or negative post-close deltas reflect GC/lifetime noise and do not prove exact bytes freed. Object cleanup counts are verified exactly.

The benchmark exits with an error on incomplete traversal, changed business results, unexpected factory/provider calls, wrong borrow reasons, or incorrect lifecycle counts. Original and optimized runs must both pass these controls.

## Cold traversal and pooled retention

```sh
python3 benchmarks/cold-traversal.py --ref 0d651ea --output benchmarks/results/cold-traversal-baseline.jsonl
python3 benchmarks/cold-traversal.py --output benchmarks/results/cold-traversal-optimized.jsonl
```

Every archetype count (1/128/512) is observed three times, each in a fresh process with tiering disabled. The separate startup project references the same generated probe but never invokes the steady-state harness. World/Runtime preparation and the caller delegate are outside measurement. It records the first traversal (including JIT and the first snapshot rental), the immediate second traversal, per-thread allocations, and full-GC retained-heap differences while reports remain alive. After the observation helper returns and disposes its World/Runtime, weak references report whether any archetypes remain rooted. It does not pretend that the first-call duration isolates ArrayPool alone.

The candidate deliberately pays a larger first-call allocation and retains a reusable cleared buffer; second-call report allocation is constant. Raw cold results expose that tradeoff independently of warmed throughput. Process-wide retained deltas remain approximate, and this is not a concurrent or structural-edit safety claim.

## Package consumers

```sh
python3 scripts/verify-packages.py
```

This packs both packages, checks their analyzer/lib layouts and SHA-256 hashes, and uses a fresh NuGet cache with the candidate feed and the normal package cache as a dependency source. It executes net8/net10 consumers of (1) the runtime package's bundled analyzer and (2) the standalone analyzer package with a fresh runtime ProjectReference. A real independent template assembly contains private component/contract fields. Checks include schema 5/2, scoped-service ownership, frozen ambiguity, Many isolation, explicit repair, 100,000 zero-allocation warm borrows, and async-only Busy/cleanup. Logs and full consumer source remain in the reported temporary output directory. `UseAppHost=false` permits managed `dotnet` execution without an extra native host package.

The script requires all dependency packages already in the normal cache; it does not silently substitute a published Arch.Behaviors package. Missing dependencies fail restore. It only builds local artifacts and does not publish packages.

Current implementation conclusions and limitations are recorded in [optimization implementation](../docs/optimization-implementation.zh-CN.md). Raw results in `results/` identify the exact source fingerprints used; older S1/S2 files are intermediate diagnostics, not the final matching-harness comparison.
