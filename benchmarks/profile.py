#!/usr/bin/env python3
"""Collect one validated steady workload at a time; never profile concurrent benchmark processes."""
import argparse
import json
import os
from pathlib import Path
import select
import shutil
import signal
import subprocess
import time

ROOT = Path(__file__).resolve().parent.parent
DLL = ROOT / 'benchmarks/Arch.Behaviors.Benchmarks/bin/Release/net10.0/Arch.Behaviors.Benchmarks.dll'
HOST = ROOT / 'benchmarks/Arch.Behaviors.ProfilingHost/bin/Release/net10.0/Arch.Behaviors.ProfilingHost.dll'
CASES = {
    'simple': ('behavior-simple', []),
    'composite': ('behavior-composite', []),
    'composite-after-simple': ('behavior-composite', ['--history', 'simple-first']),
    'arch-simple': ('arch-inline-simple', []),
    'arch-composite': ('arch-inline-composite', []),
    'arch-query-composite': ('arch-query-composite', []),
    'sparse': ('behavior-simple', ['--archetypes', '512', '--entities-per-archetype', '1']),
    'bindings16': ('behavior-simple', ['--bindings', '16']),
    'noop': ('behavior-noop', []),
    'borrow': ('borrow-ready', ['--archetypes', '1', '--entities-per-archetype', '1']),
    'cold-graph': ('cold-graph', []),
    'cold-repair': ('cold-repair', []),
}


def wait_file(path, process, timeout=75):
    deadline = time.monotonic() + timeout
    while not path.exists():
        if process.poll() is not None:
            raise RuntimeError(f'Target exited {process.returncode} before {path}; inspect target.log')
        if time.monotonic() > deadline:
            raise TimeoutError(str(path))
        time.sleep(.02)


def command(args, directory):
    scenario, extra = CASES[args.case]
    result = ['taskset', '-c', str(args.cpu), 'dotnet', str(HOST if args.seed_validation else DLL), '--suite', 'profile',
              '--scenario', scenario, '--duration-ms', str(args.duration_ms), '--warmup-ms', str(args.warmup_ms),
              '--output', str(directory / 'result.jsonl'), *extra]
    return result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--case', choices=CASES, required=True)
    parser.add_argument('--mode', choices=['timing', 'stat', 'record', 'trace', 'jit'], required=True)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--seed-validation', action='store_true', help='Run the exact benchmark correctness/setup path before profiling in the same process.')
    parser.add_argument('--cpu', type=int, default=4)
    parser.add_argument('--duration-ms', type=int, default=6000)
    parser.add_argument('--warmup-ms', type=int, default=4000)
    parser.add_argument('--trace-tool', default='/tmp/arch-behaviors-profiling-tools/dotnet-trace')
    args = parser.parse_args()
    directory = args.output.resolve()
    directory.mkdir(parents=True, exist_ok=False)
    env = os.environ.copy()
    env.pop('DOTNET_TieredCompilation', None)
    env.pop('COMPlus_TieredCompilation', None)
    target = command(args, directory)
    (directory / 'command.json').write_text(json.dumps(dict(command=target, cpu=args.cpu, mode=args.mode), indent=2))
    if args.mode == 'jit':
        env['DOTNET_JitDisasm'] = '*ForEach* *Touch* *InlineQuery* *Update*'
        env['DOTNET_JitStdOutFile'] = str(directory / 'jit.asm')
    if args.mode == 'trace':
        cmd = [args.trace_tool, 'collect', '--profile', 'dotnet-sampled-thread-time,gc-verbose,dotnet-common',
               '--providers', 'Arch-Behaviors-Profiling:0xffffffffffffffff:5',
               '--buffersize', '256', '--output', str(directory / 'trace.nettrace'), '--show-child-io', '--', *target]
        with (directory / 'collector.log').open('w') as log:
            subprocess.run(cmd, cwd=ROOT, env=env, stdout=log, stderr=subprocess.STDOUT, check=True)
    elif args.mode in ['timing', 'jit']:
        with (directory / 'target.log').open('w') as log:
            subprocess.run(target, cwd=ROOT, env=env, stdout=log, stderr=subprocess.STDOUT, check=True)
    else:
        if args.mode == 'record':
            env['DOTNET_PerfMapEnabled'] = '1'
        target += ['--gate', str(directory)]
        with (directory / 'target.log').open('w') as log, (directory / 'collector.log').open('w') as perf_log:
            process = subprocess.Popen(target, cwd=ROOT, env=env, stdout=log, stderr=subprocess.STDOUT)
            profiler = None
            try:
                wait_file(directory / 'ready.json', process)
                control, ack = directory / 'perf-control', directory / 'perf-ack'
                os.mkfifo(control)
                os.mkfifo(ack)
                ctl = os.open(control, os.O_RDWR | os.O_NONBLOCK)
                ackfd = os.open(ack, os.O_RDWR | os.O_NONBLOCK)
                common = ['--delay=-1', '--control', f'fifo:{control},{ack}', '-p', str(process.pid)]
                if args.mode == 'stat':
                    cmd = ['perf', 'stat', '-j', '-o', str(directory / 'perf-stat.json'), '-e',
                           'cycles:u,instructions:u,branches:u,branch-misses:u,cache-references:u,cache-misses:u,context-switches,minor-faults', *common]
                else:
                    cmd = ['perf', 'record', '--all-user', '--user-callchains', '-k', '1', '-o', str(directory / 'cpu.perf.data'), '-e', 'cycles:u',
                           '-F', '999', '--call-graph', 'fp', *common]
                profiler = subprocess.Popen(cmd, cwd=ROOT, stdout=perf_log, stderr=subprocess.STDOUT)

                def control_command(value):
                    os.write(ctl, (value + '\n').encode())
                    if not select.select([ackfd], [], [], 15)[0]:
                        raise RuntimeError(f'No perf ack for {value}; inspect collector.log')
                    os.read(ackfd, 4096)
                control_command('enable')
                (directory / 'go').touch()
                wait_file(directory / 'done', process)
                control_command('disable')
                profiler.send_signal(signal.SIGINT)
                profiler.wait(timeout=20)
                if profiler.returncode not in (0, 130, -signal.SIGINT):
                    raise RuntimeError(f'perf exited {profiler.returncode}')
                if args.mode == 'record':
                    for path in [Path(f'/tmp/perf-{process.pid}.map'), Path(f'/tmp/jit-{process.pid}.dump')]:
                        if path.exists():
                            shutil.copy2(path, directory / path.name)
                os.close(ctl)
                os.close(ackfd)
                (directory / 'finish').touch()
                process.wait(timeout=20)
                if process.returncode:
                    raise RuntimeError(f'Target exited {process.returncode}')
                if args.mode == 'record':
                    subprocess.run(['perf', 'inject', '--jit', '-i', str(directory / 'cpu.perf.data'),
                                    '-o', str(directory / 'cpu.jitted.perf.data')], cwd=directory,
                                   stdout=perf_log, stderr=perf_log,
                                   env={**os.environ, 'DEBUGINFOD_URLS': ''}, timeout=60, check=True)
                    with (directory / 'perf-report.txt').open('w') as report:
                        subprocess.run(['perf', 'report', '--stdio', '--no-children', '--call-graph', 'none', '--percent-limit', '.2',
                                        '--sort', 'symbol', '-i', str(directory / 'cpu.jitted.perf.data')],
                                       stdout=report, stderr=perf_log,
                                       env={**os.environ, 'DEBUGINFOD_URLS': ''}, timeout=30, check=True)
            finally:
                if profiler is not None and profiler.poll() is None:
                    profiler.terminate()
                    profiler.wait()
                if process.poll() is None:
                    process.terminate()
                    process.wait()
    rows = [json.loads(line) for line in (directory / 'result.jsonl').read_text().splitlines()]
    result = next(row for row in rows if row['kind'] == 'profile-result')
    assert result['validated']
    m = result['metrics']
    print(json.dumps(dict(case=args.case, mode=args.mode, nsPerOp=m['ElapsedMs']*1e6/m['Operations'],
                         bytesPerOp=m['ThreadAllocatedBytes']/m['Operations'], gcPauseMs=m['GcPauseMs'],
                         operations=m['Operations'], output=str(directory))), flush=True)


if __name__ == '__main__':
    main()
