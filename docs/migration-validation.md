# Arch.Behaviors migration validation

Validated on 2026-10-16 with .NET SDK 10.0.111. This is the naming-migration record at 292e3fd; later correctness changes are documented in runtime-correctness.md. Scope: the complete Behavior naming strategy and migration into a real directory under SomeConcepts. Validation covers the final source tree; only documentation/commit bookkeeping follows these checks.

## Location and history

- Real repository: `/home/liyif/项目/SomeConcepts/Arch.Behaviors`.
- Branch: `refactor/behavior-naming`; migration base: `f7ca9997093e699d6a95a0b5b187ff750e2d0738`.
- The original Arch.Bean symlink and repository remain at that base, with only the pre-existing untracked naming proposal. The new repository has an independent Git index and retains the original commit history/remotes.
- No remote push or package publication was performed.

## Requirement audit

| Requirement | Evidence/result |
|---|---|
| Complete declared-type coverage | Compared every non-generated C# class/struct/interface/record/enum/delegate against the strategy: runtime 24, generator 20, tests 47, sample 22. All 113 match; 105 renamed, 8 retained. |
| Project and namespace identity | Arch.Behaviors solution and four projects build; generator project is flattened; assembly/package IDs and version 0.2.0-alpha1 are consistent. |
| Preserve existing test behavior | TRX reports total 33, passed 33, failed 0, not executed 0 on net10.0. No test assertions or cases removed. |
| Runnable generated sample | In-tree sample runs successfully; package-consumer output matches the original after normalizing intended renamed labels and incidental contract IDs/signature hash codes. |
| Runtime NuGet package | Contains lib/net6.0, lib/net8.0, lib/net10.0, one analyzer DLL and build/Arch.Behaviors.props. |
| Standalone generator package | Contains one analyzer DLL and portable PDB, has no unintended Roslyn dependency entries. Consumer supplies runtime independently. |
| Symbol packages | Both snupkg archives contain PDB content. |
| Package consumption | Fresh isolated cache; runtime-only package consumer and standalone generator consumer both compile for net6.0, net8.0, net10.0. Their cached package archives match the final local archives byte-for-byte. |
| Runtime behavior across available hosts | Both consumption forms run on net8.0 and net10.0, matching original sample business results. net6.0 was compiled only; no net6 runtime is installed. |
| Automatic registration | Consumer startup asserts exactly ten sample implementations, with no duplicate descriptor type. |
| Diagnostic identity | Separate invalid declaration compilations observe ARCHBEHAVIOR001 through ARCHBEHAVIOR007; no old diagnostic IDs appear in compiler output. |
| Generator opt-out | In consumer PropertyGroup, true compiles a deliberately invalid Behavior marker without generation and registry stays empty. Analyzer item inspection finds zero behavior analyzer entries and retains SDK analyzers. |
| Incremental opt-out switching | Same project switches true → false → true without cleaning: false restores ARCHBEHAVIOR001; true returns to a successful build. Default loading has exactly one behavior analyzer. |
| Historical identity records | Original AnalyzerReleases.Shipped.md retained; Unshipped records seven new and seven removed IDs. README includes one-to-one diagnostic migration. |
| Scope | Existing resolution, resource, pooling and inheritance limitations are documented and preserved. Package configuration fixes are separate from the naming commit. |

## Main commands

Run from the new repository root:

```bash
dotnet build Arch.Behaviors.sln --no-restore
dotnet test Arch.Behaviors.sln --no-build --no-restore --logger "trx;LogFileName=behavior-migration.trx"
dotnet run --project Arch.Behaviors.Sample/Arch.Behaviors.Sample.csproj --no-build --no-restore
dotnet pack Arch.Behaviors/Arch.Behaviors.csproj -c Release --no-restore
dotnet pack Arch.Behaviors.SourceGenerators/Arch.Behaviors.SourceGenerators.csproj -c Release --no-build --no-restore
```

Additional consumption tests used isolated temporary projects and caches under `/tmp/arch-behaviors-verification`. These are session evidence, not dependencies of this repository:

- `final-consumers/RuntimeConsumer`: only PackageReference Arch.Behaviors.
- `final-consumers/StandaloneConsumer`: runtime ProjectReference plus standalone generator PackageReference.
- `final-consumers/OptOutConsumer`: opt-out, registration absence, preserved analyzers and incremental switching.
- `final-consumers/DiagnosticConsumer`: seven separate invalid authoring shapes, with captured compiler logs.
- `test-results/behavior-migration.trx`: complete existing suite result.
- `check-consumers.py` and `check-diagnostics.py`: the session's direct validation drivers.

The complete build retains one CS0649 warning for the existing unused TestTile.X fixture field. Consumer net6 builds emit the SDK's NETSDK1138 framework warning. Neither is a newly introduced compilation failure.

## Standards

Reviewed the full migration diff against AGENTS.md and the original conventions. No hard standard violations or actionable new design smells remain. One low-priority group of naming-description inconsistencies was corrected: generated binding method names, component attribute names, catalog registration description and the moved enum's XML reference. The incremental opt-out follow-up was reviewed separately with no remaining findings.

## Spec

Reviewed against docs/naming-strategy.zh-CN.md and the user's real-directory migration request. No material missing requirements, unintended runtime behavior changes or incorrect implementations remain. Package configuration corrections satisfy the independent-consumption validation gates. Existing runtime ambiguity, incomplete inheritance, mutable registration and lease ownership are explicitly retained for later work.

Review totals: Standards 0 remaining; Spec 0 remaining.

## Final package fingerprints

| Archive | SHA-256 |
|---|---|
| `Arch.Behaviors.0.2.0-alpha1.nupkg` | `0855d41d432183072f5e21b48267023aee4e2808f5575d0d078ec057d970ecdb` |
| `Arch.Behaviors.0.2.0-alpha1.snupkg` | `7d266aebaf0886f5c8f7a2892c3563892891d5f27c76c806af244939ac243359` |
| `Arch.Behaviors.SourceGenerators.0.2.0-alpha1.nupkg` | `aea967f22d93353dbece089dc6d0a76aefaeed476845dce793643ecf691335b1` |
| `Arch.Behaviors.SourceGenerators.0.2.0-alpha1.snupkg` | `515257dd6a792f9bdd5e2bbfe08d2628feb22dc87cdd4df8a09729a3b3497756` |

Archives are local verification outputs, not published releases. Git metadata inside archives reflects the checkout at pack time; later commits that only record this validation do not change the tested runtime behavior.
