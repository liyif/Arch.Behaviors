# Behavior runtime benchmarks

## Damage settlement with BenchmarkDotNet

The [business benchmark](../docs/damage-benchmark.zh-CN.md) compares the same ordered damage pipeline across one branching Arch query, ten ordered Arch systems, generated specialized Arch queries and prefilled Behavior graphs. It has an independent scalar oracle. Run from the repository root with .NET 10 and Python 3.12+ on PATH. The build generates strongly typed callbacks in the project's intermediate directory.

```sh
project=benchmarks/Arch.Behaviors.DamageBenchmarks
dotnet run -c Release --project "$project" -- --verify
dotnet run -c Release --project "$project" -- --filter '*'
dotnet run -c Release --project "$project" -- --startup --filter '*'
DAMAGE_MATRIX=1 dotnet run -c Release --project "$project" -- --filter '*Mixed-4096-128x1*'
```

The default steady run covers 3 layouts × 7 implementations. `Behaviors` uses classes. `Boxed` keeps the class root and uses struct providers via interfaces. `Embedded` specializes the class root over the calculator and optional shield. `Values` also makes the root a struct. Many still uses interface arrays in all four variants.

Use `--specialization --filter '*'` for uncached plan compilation, the first traversal of fresh prepared graphs and repeated chunk binding including borrow/return. Each case uses a pre-existing World with 4096 targets across 1, 32 or 128 archetypes. This suite excludes process startup and warms the JIT before measurement.

Each steady-state operation processes a whole frame. Use `DAMAGE_MATRIX=1` with `--filter '*'` for all 13 steady scenarios. The startup suite measures fresh World creation through disposal, including the first hit per target. Both use a four-second prewarm before BenchmarkDotNet calibration. Run the verifier separately to include all 256 capability masks. No benchmarks are included in the product packages.

### Dispatch and JIT controls

`--dispatch` holds the Mixed workload at 4,096 entities, 32 archetypes and eight graphs per pool. `Frame` times settlement. `Bind` only borrows, binds every chunk and returns the graph. Both verify against the oracle before measurement. See the [control matrix and Tier1 evidence](../docs/damage-benchmark.zh-CN.md#控制变量与-jit-汇编).

```sh
cd benchmarks/Arch.Behaviors.DamageBenchmarks
dotnet build -c Release
dotnet run -c Release --no-build -- --dispatch --filter '*Frame*'
dotnet run -c Release --no-build -- --dispatch --filter '*Bind*' --launchCount 1 --warmupCount 3 --iterationCount 7 --iterationTime 120
out=$(mktemp -d)
python3 capture-jit.py "$out/pgo"
python3 capture-jit.py "$out/off" --envVars DOTNET_TieredPGO:0
```

Use a new destination per capture. The .NET 10 script runs the Release DLL, matches each BenchmarkDotNet launch to its own optimized code and saves `launches.csv`, the log and per-launch assembly. Use `--filter '*Frame*Mode*Hybrid*'` for a narrower capture, or `--summarize` to re-read an existing log and combined dump. The parser expects the English BDN 0.15.8 log and microsecond-scale frame results. It excludes Tier0 and OSR versions. The recorded Linux runs used `taskset -c 6` before each command.

## Runtime microbenchmarks and profiling

Run from the repository root with Python 3.12+ and a .NET 10 SDK. The harness uses ordinary ProjectReference dependencies and real generated declarations; no absolute binary paths, prebuilt test assemblies, test framework, or global behavior registrations are required.

```sh
python3 benchmarks/run.py --ref 0d651ea --tiering off --output benchmarks/results/baseline-tier0.jsonl
python3 benchmarks/run.py --tiering off --output benchmarks/results/optimized-tier0.jsonl
python3 benchmarks/run.py --tiering default --output benchmarks/results/optimized-default.jsonl
python3 benchmarks/compare.py benchmarks/results/baseline-tier0.jsonl benchmarks/results/optimized-tier0.jsonl
```

`--ref` extracts tracked runtime/generator sources to a temporary directory and copies the **current harness source** into that snapshot. It does not change the checkout. Both paths build Release, then execute the compiled harness. Run baseline/candidate sequentially while other CPU-intensive work is idle. `--suite hot|cold|memory|warm|all` limits a family; `--filter text` selects timing scenario names. Filtered-out fixtures are still set up for validation, so process duration is not a benchmark result.

JSONL contains environment, source SHA-256 fingerprints (runtime, generator, harness), all five timing/allocation samples, medians and range, and memory observations. Default-tiering results are separate; each scenario warms for at least 250 ms as well as its minimum operation count to allow background JIT promotion. Actual warmup counts are recorded per row. This reduces startup bias but does not prove every method has reached its final JIT tier. The comparer refuses different harness/generator hashes, environment or sampling settings. Nanosecond timings are machine-specific and are never unit-test assertions.

## Coverage and controls

- Healthy borrowing: 1/8/128/1024 idle graphs. Ordinary and capability borrowing: 1/32/128/512 archetypes.
- Mixed health: one Ready graph among degraded entries, capability held by another lease (Busy), and all graphs unavailable. Returning the sole Ready graph puts it at the queue tail after the first successful borrow; these are **steady tail** measurements. First-call head/middle/tail selection and preservation of remaining queue order are separate public-interface regressions in `BehaviorOptimizationTests`.
- Traversal: one entity per archetype, fixed 4096 total entities with changing archetype count, fixed archetype count with 1/4096/32768 entities, and 1/4/16 component-binding behaviors. The same scene uses both static and reused capturing delegates; creation of a delegate at each user call is deliberately excluded.
- Composite traversal: two template layers, two component fields, service/resource injection, One, Optional, Many and RequireAll. The primary Arch control uses public `World.InlineQuery` with a struct callback and reads the same component/dependency objects for every entity. It uses known concrete types and array lengths where appropriate; no hand-written archetype/chunk loops or manually precomputed composite delta. Reused delegate `World.Query` is also reported. Varied services/resources/effect counts validate per-entity equivalence before timing.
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

This packs both packages, checks their analyzer/lib layouts and SHA-256 hashes, and uses a fresh NuGet cache with the candidate feed and the normal package cache as a dependency source. It executes net8/net10 consumers of (1) the runtime package's bundled analyzer and (2) the standalone analyzer package with a fresh runtime ProjectReference. A real independent template assembly contains private component/contract fields. Checks include schema 6/2, embedded generic structs, scoped-service ownership, frozen ambiguity, Many isolation, explicit repair, 100,000 zero-allocation warm borrows, and async-only Busy/cleanup. Logs and full consumer source remain in the reported temporary output directory. `UseAppHost=false` permits managed `dotnet` execution without an extra native host package.

The script requires all dependency packages already in the normal cache; it does not silently substitute a published Arch.Behaviors package. Missing dependencies fail restore. It only builds local artifacts and does not publish packages.

Raw results in `results/` identify the exact source fingerprints used; older S1/S2 files are intermediate diagnostics, not the final matching-harness comparison.

## Fully prefilled graph buffers

```sh
python3 benchmarks/run.py --suite warm --tiering default --output benchmarks/results/warm-loop-candidate.jsonl
python3 benchmarks/run.py --ref d5b4103 --suite warm --tiering default --output benchmarks/results/warm-loop-baseline.jsonl
python3 benchmarks/compare.py benchmarks/results/warm-loop-baseline.jsonl benchmarks/results/warm-loop-candidate.jsonl
```

This explicit steady loop uses 32 archetypes and 4096 entities, with 1/8/128 prefilled idle graphs per pool, both simple and composite business code. Prefill, World/Runtime creation and validation stay outside timing. Each scenario warms for at least 2000 ms and measures five samples of 4096 traversals. Reused callbacks perform no per-entity visit counter. JSONL includes a `warm-loop-validation` row proving no pool expansion, unchanged graph/idle counts, no factory/provider calls, no skipped entities and zero outstanding leases. Equivalent public InlineQuery and reused-delegate Query controls are measured at pool size 8. Dependency references are obtained before timing under a live lease, and both controls execute without runtime/graph calls inside the measured loop. `all` includes this suite.

Timing rows now record minimum warmup iterations and milliseconds. The comparer checks those policies, rather than requiring the same number of actual timed-warmup iterations on runtimes with different throughput. Older archived rows retain their original fields and source hashes. Results and interpretation: [fully prefilled loop](../docs/warm-loop-benchmark.zh-CN.md).

## Equivalent business controls (correction)

Earlier `arch/direct`/`warm-direct` rows precomputed the composite increment as seven and only compared final component writes. They are archived lower-bound observations, not a fair complete-business baseline. Use `arch/inline-equivalent` as the optimized public-API baseline and `arch/query-equivalent` as the delegate alternative. Both access the actual injected dependency objects while a setup lease remains alive; provider-reference arrays are prepared once from the injected collections, and lengths are still read in the entity callback; composite work reads Options, Service, LeafBehavior.Step, optional dependency and the two prepared effect-array lengths for every entity. Setup resolves object identities once, just as a hand-written Arch system can retain dependencies. No dependency lookup, factory, graph operation or delegate allocation occurs per entity in the controls. Simple controls request only Value.

`equivalent-work-validation` rows vary option/service values and effect counts 0/1/2. Behavior, inline query and delegate query must produce the expected value in every entity, not just matching aggregate sums. JIT optimizations remain enabled. Current results and limitations: [equivalent Arch comparison](../docs/equivalent-arch-benchmark.zh-CN.md).

## CPU, JIT and allocation profiling

The [profiling report](../docs/performance-profile.zh-CN.md) contains validated timing, native CPU samples, hardware counters, EventPipe allocation stacks, JIT code and a Many-array ablation. Small artifacts and checksums are in [results/profiling-20261023](results/profiling-20261023/manifest.json); large traces remain under the temporary paths listed there.

Build the benchmark in Release, then collect one process at a time:

```sh
python3 benchmarks/profile.py --case composite --mode timing --output /tmp/behavior-timing
python3 benchmarks/profile.py --case composite-after-simple --mode stat --output /tmp/behavior-stat
python3 benchmarks/profile.py --case sparse --mode record --output /tmp/behavior-cpu
python3 benchmarks/profile.py --case composite --mode trace --output /tmp/behavior-trace
python3 benchmarks/profile.py --case composite --mode jit --output /tmp/behavior-jit
python3 benchmarks/ablate-many.py --output /tmp/behavior-arrays
```

Output directories must be new/empty. `profile.py` defaults to CPU 4, four seconds of warmup and six seconds of measurement; use `--cpu` on other machines. Trace mode needs dotnet-trace (default path `/tmp/arch-behaviors-profiling-tools/dotnet-trace`, overridable with `--trace-tool`); stat/record need Linux perf user-event permission. Build `Arch.Behaviors.TraceAnalysis` to parse measurement-bounded traces and `Arch.Behaviors.ProfilingHost` for validation-history, post-measurement type inspection and `--probe-skips`. Neither tool is part of the product runtime. Full commands and known sampling/PGO limitations are in the report.

Keep isolated and mixed-call-history results separate. Current simple Tier1 code can inline the callback and business method; composite code can take interface fallbacks depending on its history. A fixed warmup time alone does not prove every sample has converged. Use the fastest valid optimized public Arch query control, retain raw samples, and never replace dependency accesses with a precomputed constant.

For source-level optimization comparisons, `compare-priority.py` builds two independent roots, validates the equivalent workloads, then executes each case in a fresh process in baseline/candidate/candidate/baseline order:

```sh
python3 benchmarks/compare-priority.py --baseline /tmp/baseline-source --output /tmp/priority-abba
```

The baseline must contain the previous runtime plus the identical current benchmark/generator sources. The script verifies source fingerprints, records commands and all per-run results, and compares simple/composite/mixed-history/sparse/binding workloads, public Arch controls and cold construction. `--cases`, `--cpu`, `--warmup-ms` and `--duration-ms` select the protocol. It never changes either source root, apart from normal build output; do not edit runtime/harness sources during a run.

The implemented Many-view/ForEach changes and their matched ABBA/warm results are recorded in [priority optimizations](../docs/priority-optimizations.zh-CN.md).
