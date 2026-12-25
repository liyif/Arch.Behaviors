"""Capture Tier1 code from the measured BenchmarkDotNet processes, in launch order."""
import csv
import os
from pathlib import Path
import re
import statistics
import subprocess
import sys


def run(output, options):
    project = Path(__file__).resolve().parent
    dll = project / 'bin/Release/net10.0/Arch.Behaviors.DamageBenchmarks.dll'
    methods = ('*DispatchBenchmarks:Setup *TakeDamage* *ForEach* *<Run>b__* '
               '*ValueDamage:Run *:Modify *:OnDamage *:BindComponents')
    env = dict(os.environ, DOTNET_JitDisasm=methods,
               DOTNET_JitDisasmAssemblies='Arch.Behaviors Arch.Behaviors.DamageBenchmarks',
               DOTNET_JitStdOutFile=str(output / 'combined.asm'))
    # JitStdOutFile appends. Each run needs its own empty directory.
    output.mkdir(parents=True, exist_ok=False)
    if '--filter' not in options:
        options = ['--filter', '*Frame*', *options]
    with (output / 'run.log').open('w') as log:
        subprocess.run(['dotnet', dll, '--dispatch', '--launchCount', '2',
                        '--warmupCount', '3', '--iterationCount', '7', '--iterationTime', '120',
                        '--artifacts', output / 'bdn', *options], cwd=project, env=env, stdout=log,
                       stderr=subprocess.STDOUT, check=True)


def summarize(output):
    log = (output / 'run.log').read_text()
    launches = []
    for case in log.split('// Benchmark: DispatchBenchmarks.Frame: ')[1:]:
        mode = re.search(r'Mode=(\w+)', case)[1]
        for launch in case.split('// Launch: ')[1:]:
            pid = re.search(r'Benchmark Process (\d+) has exited with code 0', launch)[1]
            samples = re.findall(r'WorkloadResult.*?, ([\d.]+) us/op', launch)
            launches.append((mode, launch.split()[0], pid, statistics.mean(map(float, samples))))

    # BDN executes one launch at a time. Each child JITs Setup exactly once.
    marker = '; Assembly listing for method Arch.Behaviors.DamageBenchmarks.DispatchBenchmarks:Setup():this (Tier0)'
    parts = (output / 'combined.asm').read_text().split(marker)[1:]
    if not launches or len(parts) != len(launches):
        raise RuntimeError(f'Cannot match {len(parts)} assembly sections to {len(launches)} launches')

    with (output / 'launches.csv').open('w', newline='') as summary:
        writer = csv.writer(summary, lineterminator='\n')
        writer.writerow(['Mode', 'Launch', 'PID', 'MeanUs', 'LoopBytes', 'RootBytes', 'HelperCalls',
                         'LoopHasMany', 'LoopDirectTargets', 'LoopHasInterfaceFallback'])
        for (mode, number, pid, mean), part in zip(launches, parts):
            blocks = [b for b in part.split('; Assembly listing for method ')[1:]
                      if b.splitlines()[0].endswith('(Tier1)')]
            loop, = [b for b in blocks if 'BehaviorRuntime:ForEach' in b.splitlines()[0]]
            roots = [b for b in blocks if ':TakeDamage()' in b.splitlines()[0]]
            if not roots:
                raise RuntimeError(f'{mode} {pid}: no optimized root')
            def size(block):
                return int(re.search(r'Total bytes of code (\d+)', block)[1])
            direct = sorted(set(re.findall(r'call +\[Arch\.Behaviors\.DamageBenchmarks\.(.+?):TakeDamage', loop)))
            writer.writerow([mode, number, pid, round(mean, 3), size(loop), sum(map(size, roots)),
                             sum(b.count('ValueDamage:Run[') for b in roots + [loop]),
                             'IModifier:Modify' in loop, '|'.join(direct), 'IDamageable:TakeDamage' in loop])
            with (output / f'{mode}-{number}.asm').open('w') as dump:
                for block in blocks:
                    if block.startswith('Arch.Behaviors.'):
                        dump.write('; Assembly listing for method ' + block)


if __name__ == '__main__':
    destination = Path(sys.argv[1]).resolve()
    if sys.argv[2:] != ['--summarize']:
        run(destination, sys.argv[2:])
    summarize(destination)
    print(destination / 'launches.csv')
