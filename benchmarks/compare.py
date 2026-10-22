#!/usr/bin/env python3
"""Compare timing medians and allocations from matching JSONL benchmark runs."""
import argparse
import json
from pathlib import Path


def load(path):
    rows = [json.loads(line) for line in path.read_text().splitlines()]
    environment = next(row for row in rows if row['kind'] == 'environment')
    timings = {row['name']: row for row in rows if row['kind'] == 'timing'}
    assert len(timings) == sum(row['kind'] == 'timing' for row in rows), 'Duplicate scenario names'
    return environment, timings


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('baseline', type=Path)
    parser.add_argument('candidate', type=Path)
    arguments = parser.parse_args()
    before_env, before = load(arguments.baseline)
    after_env, after = load(arguments.candidate)
    for field in ['harnessSourceHash', 'generatorSourceHash', 'runtime', 'sdk', 'os', 'cpu', 'serverGc', 'tieredCompilation', 'configuration']:
        if before_env.get(field) != after_env.get(field):
            raise ValueError(f'Incompatible comparison: {field}')
    if before.keys() != after.keys():
        raise ValueError('Scenario sets differ')
    print('| Scenario | Before ns | After ns | Before/after | Before B/op | After B/op |')
    print('|---|---:|---:|---:|---:|---:|')
    for name, old in before.items():
        new = after[name]
        if (old['iterations'], old['warmup']) != (new['iterations'], new['warmup']):
            raise ValueError(f'Sampling settings differ: {name}')
        print(f"| {name} | {old['medianNs']:.1f} | {new['medianNs']:.1f} | {old['medianNs'] / new['medianNs']:.2f} | {old['bytesPerOperation']:.1f} | {new['bytesPerOperation']:.1f} |")


if __name__ == '__main__':
    main()
