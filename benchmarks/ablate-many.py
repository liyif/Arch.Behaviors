#!/usr/bin/env python3
"""Counterfactual: change only the benchmark's Many field representation in an isolated source copy."""
import argparse
import difflib
import io
import json
from pathlib import Path
import shutil
import subprocess
import tarfile
import tempfile

ROOT = Path(__file__).resolve().parent.parent
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--original-warm-only', action='store_true')
parser.add_argument('--output', type=Path, required=True, help='New or empty result directory.')
parser.add_argument('--cpu', type=int, default=4)
options = parser.parse_args()
OUTPUT = options.output.resolve()
OUTPUT.mkdir(parents=True, exist_ok=True)
if any(OUTPUT.iterdir()):
    parser.error('--output must be empty; existing measurements are never overwritten')
archive = subprocess.check_output(['git', 'archive', 'HEAD'], cwd=ROOT)
with tempfile.TemporaryDirectory(prefix='arch-many-array-') as temporary:
    root = Path(temporary)
    with tarfile.open(fileobj=io.BytesIO(archive)) as contents:
        contents.extractall(root, filter='data')
    for folder in ['Arch.Behaviors', 'Arch.Behaviors.SourceGenerators', 'benchmarks/Arch.Behaviors.Benchmarks']:
        shutil.rmtree(root / folder)
        shutil.copytree(ROOT / folder, root / folder, ignore=shutil.ignore_patterns('bin', 'obj'))
    shutil.copy2(ROOT / 'benchmarks/profile.py', root / 'benchmarks/profile.py')
    path = root / 'benchmarks/Arch.Behaviors.Benchmarks/Behaviors.cs'
    original = path.read_text()
    assert original.count('private IReadOnlyList<IEffect> _many;') == 1
    assert original.count('private IReadOnlyList<IEffect> _all;') == 1
    changed = original.replace('private IReadOnlyList<IEffect> _many;', 'private IEffect[] _many;')
    changed = changed.replace('private IReadOnlyList<IEffect> _all;', 'private IEffect[] _all;')
    changed = changed.replace('_many.Count + _all.Count', '_many.Length + _all.Length')
    path.write_text(changed)
    (OUTPUT / 'many-array-variant.diff').write_text(''.join(difflib.unified_diff(
        original.splitlines(keepends=True), changed.splitlines(keepends=True),
        fromfile='Behaviors.cs:current', tofile='Behaviors.cs:arrays')))
    subprocess.run(['dotnet', 'build', 'benchmarks/Arch.Behaviors.Benchmarks/Arch.Behaviors.Benchmarks.csproj',
                    '-c', 'Release', '--verbosity', 'quiet'], cwd=root, check=True)
    subprocess.run(['dotnet', 'benchmarks/Arch.Behaviors.Benchmarks/bin/Release/net10.0/Arch.Behaviors.Benchmarks.dll',
                    '--suite', 'warm', '--filter', '__validation_only__', '--output', str(OUTPUT / 'many-array-validation.jsonl')],
                   cwd=root, check=True)
    if not options.original_warm_only:
        for round_number in [1, 2]:
            for case in ['composite', 'composite-after-simple']:
                subprocess.run(['python3', 'benchmarks/profile.py', '--case', case, '--mode', 'timing',
                                '--cpu', str(options.cpu), '--duration-ms', '4000', '--output', str(OUTPUT / f'arrays-{case}-{round_number}')],
                               cwd=root, check=True)
        subprocess.run(['python3', 'benchmarks/profile.py', '--case', 'composite', '--mode', 'jit',
                        '--cpu', str(options.cpu), '--duration-ms', '2000', '--output', str(OUTPUT / 'arrays-jit-composite')], cwd=root, check=True)
    subprocess.run(['taskset', '-c', str(options.cpu), 'dotnet', 'benchmarks/Arch.Behaviors.Benchmarks/bin/Release/net10.0/Arch.Behaviors.Benchmarks.dll',
                    '--suite', 'warm', '--output', str(OUTPUT / 'many-array-original-warm.jsonl')], cwd=root, check=True)
