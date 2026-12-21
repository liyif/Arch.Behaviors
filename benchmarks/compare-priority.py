#!/usr/bin/env python3
"""Compare source roots with fresh-process cases in ABBA order; no concurrent benchmark jobs."""
import argparse
import json
import os
from pathlib import Path
import statistics
import subprocess

ROOT = Path(__file__).resolve().parent.parent
PROJECT = Path('benchmarks/Arch.Behaviors.Benchmarks/Arch.Behaviors.Benchmarks.csproj')
DLL = PROJECT.parent / 'bin/Release/net10.0/Arch.Behaviors.Benchmarks.dll'
CASES = {
    'simple': ['--scenario', 'behavior-simple'],
    'composite': ['--scenario', 'behavior-composite'],
    'composite-after-simple': ['--scenario', 'behavior-composite', '--history', 'simple-first'],
    'sparse': ['--scenario', 'behavior-simple', '--archetypes', '512', '--entities-per-archetype', '1'],
    'bindings16': ['--scenario', 'behavior-simple', '--bindings', '16'],
    'arch-simple': ['--scenario', 'arch-inline-simple'],
    'arch-composite': ['--scenario', 'arch-inline-composite'],
    'cold-graph': ['--scenario', 'cold-graph'],
}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--baseline', type=Path, required=True, help='Independent source copy of the previous implementation.')
    parser.add_argument('--candidate', type=Path, default=ROOT)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--cpu', type=int, default=4)
    parser.add_argument('--duration-ms', type=int, default=4000)
    parser.add_argument('--warmup-ms', type=int, default=4000)
    parser.add_argument('--cases', nargs='+', choices=CASES, default=list(CASES))
    args = parser.parse_args()
    out = args.output.resolve()
    out.mkdir(parents=True, exist_ok=False)
    roots = dict(baseline=args.baseline.resolve(), candidate=args.candidate.resolve())
    env = os.environ.copy()
    # Explicit default tiering; inherited diagnostic knobs must not silently change the comparison.
    knobs = [name for name in env if name.startswith(('DOTNET_', 'COMPlus_')) and any(
        key in name.lower() for key in ['tiered', 'quickjit', 'jitdisasm', 'jitstdout', 'diagnosticport', 'perfmap'])]
    for name in knobs:
        env.pop(name)
    (out / 'protocol.json').write_text(json.dumps(dict(order=['baseline', 'candidate', 'candidate', 'baseline'],
        cases=args.cases, cpu=args.cpu, durationMs=args.duration_ms, warmupMs=args.warmup_ms,
        roots={k: str(v) for k, v in roots.items()}, clearedEnvironmentKnobs=knobs), indent=2))
    for label, root in roots.items():
        with (out / f'{label}-build.log').open('w') as log:
            subprocess.run(['dotnet', 'build', str(PROJECT), '-c', 'Release', '--verbosity', 'quiet'],
                           cwd=root, env=env, stdout=log, stderr=subprocess.STDOUT, check=True)
        subprocess.run(['taskset', '-c', str(args.cpu), 'dotnet', str(DLL), '--suite', 'warm',
                        '--filter', '__validation_only__', '--output', str(out / f'{label}-validation.jsonl')],
                       cwd=root, env=env, check=True)
    measurements = []
    for round_number, label in enumerate(['baseline', 'candidate', 'candidate', 'baseline'], 1):
        root = roots[label]
        for case in args.cases:
            name = f'{round_number}-{label}-{case}'
            command = ['taskset', '-c', str(args.cpu), 'dotnet', str(DLL), '--suite', 'profile',
                       '--duration-ms', str(args.duration_ms), '--warmup-ms', str(args.warmup_ms),
                       '--runtime-ref', label, '--output', str(out / f'{name}.jsonl'), *CASES[case]]
            (out / f'{name}.command.json').write_text(json.dumps(dict(cwd=str(root), command=command), indent=2))
            with (out / f'{name}.log').open('w') as log:
                subprocess.run(command, cwd=root, env=env, stdout=log, stderr=subprocess.STDOUT, check=True)
            rows = [json.loads(line) for line in (out / f'{name}.jsonl').read_text().splitlines()]
            info = next(row for row in rows if row['kind'] == 'environment')
            result = next(row for row in rows if row['kind'] == 'profile-result')
            assert result['validated']
            metrics = result['metrics']
            row = dict(round=round_number, label=label, case=case, path=f'{name}.jsonl',
                       ns=metrics['ElapsedMs']*1e6/metrics['Operations'],
                       bytes=metrics['ThreadAllocatedBytes']/metrics['Operations'],
                       runtimeHash=info['runtimeSourceHash'], generatorHash=info['generatorSourceHash'],
                       harnessHash=info['harnessSourceHash'])
            measurements.append(row)
            print(json.dumps(row), flush=True)
            (out / 'measurements.json').write_text(json.dumps(measurements, indent=2))
    assert len({r['harnessHash'] for r in measurements}) == 1, 'Different harness sources'
    assert len({r['generatorHash'] for r in measurements}) == 1, 'Different generators'
    for label in roots:
        assert len({r['runtimeHash'] for r in measurements if r['label'] == label}) == 1
    table = ['| Case | Baseline ns (two runs) | Candidate ns (two runs) | Improvement |',
             '|---|---:|---:|---:|']
    for case in args.cases:
        before = [r['ns'] for r in measurements if r['case'] == case and r['label'] == 'baseline']
        after = [r['ns'] for r in measurements if r['case'] == case and r['label'] == 'candidate']
        gain = (1-statistics.mean(after)/statistics.mean(before))*100
        table.append(f'| {case} | {before[0]:.2f} / {before[1]:.2f} | {after[0]:.2f} / {after[1]:.2f} | {gain:.2f}% |')
    (out / 'comparison.md').write_text('\n'.join(table)+'\n')
    print('\n'.join(table))


if __name__ == '__main__':
    main()
