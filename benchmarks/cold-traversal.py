#!/usr/bin/env python3
"""Observe first/repeated traversal and pool retention in a new process for every sample."""
import argparse
import json
import os
from pathlib import Path
import subprocess
import tempfile
from run import ROOT, PROJECT, source_root

STARTUP_PROJECT = Path("benchmarks/Arch.Behaviors.TraversalStartup/Arch.Behaviors.TraversalStartup.csproj")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--ref")
    parser.add_argument("--output", type=Path, required=True)
    arguments = parser.parse_args()
    arguments.output = arguments.output.resolve()
    arguments.output.parent.mkdir(parents=True, exist_ok=True)
    env = os.environ.copy()
    env["DOTNET_TieredCompilation"] = "0"
    with source_root(arguments.ref, [PROJECT.parent, STARTUP_PROJECT.parent]) as (root, ref):
        subprocess.run(["dotnet", "build", str(STARTUP_PROJECT), "-c", "Release", "--verbosity", "quiet"], cwd=root, env=env, check=True)
        with tempfile.TemporaryDirectory(prefix="arch-behaviors-traversal-") as temporary:
            sample = Path(temporary) / "sample.json"
            with arguments.output.open("w") as output:
                for count in [1, 128, 512]:
                    for repetition in range(3):
                        subprocess.run(["dotnet", "run", "--project", str(STARTUP_PROJECT), "-c", "Release", "--no-build", "--",
                            "--archetypes", str(count), "--runtime-ref", ref, "--output", str(sample)], cwd=root, env=env, check=True)
                        row = json.loads(sample.read_text())
                        row["repetition"] = repetition + 1
                        output.write(json.dumps(row) + "\n")
                        output.flush()
    print(f"Cold traversal results: {arguments.output}")


if __name__ == "__main__":
    main()
