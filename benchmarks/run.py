#!/usr/bin/env python3
"""Run the same generated-workload harness against the working tree or a Git snapshot."""
import argparse
from contextlib import contextmanager
import io
import os
from pathlib import Path
import shutil
import subprocess
import tarfile
import tempfile

ROOT = Path(__file__).resolve().parent.parent
PROJECT = Path("benchmarks/Arch.Behaviors.Benchmarks/Arch.Behaviors.Benchmarks.csproj")


def git(*arguments):
    return subprocess.check_output(["git", *arguments], cwd=ROOT, text=True).strip()


def run(root, arguments, runtime_ref):
    env = os.environ.copy()
    if arguments.tiering == "off":
        env["DOTNET_TieredCompilation"] = "0"
    else:
        env.pop("DOTNET_TieredCompilation", None)
    subprocess.run(["dotnet", "build", str(PROJECT), "-c", "Release", "--verbosity", "quiet"], cwd=root, env=env, check=True)
    subprocess.run([
        "dotnet", "run", "--project", str(PROJECT), "-c", "Release", "--no-build", "--",
        "--suite", arguments.suite, "--filter", arguments.filter,
        "--output", str(arguments.output.resolve()), "--runtime-ref", runtime_ref,
        "--harness-ref", git("rev-parse", "HEAD") + ("+dirty" if git("status", "--porcelain") else ""),
    ], cwd=root, env=env, check=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--ref", help="Runtime/generator Git ref; current harness is copied into a temporary source snapshot")
    parser.add_argument("--suite", choices=["all", "hot", "cold", "memory", "warm"], default="all")
    parser.add_argument("--filter", default="")
    parser.add_argument("--tiering", choices=["off", "default"], default="default")
    parser.add_argument("--output", type=Path, required=True)
    arguments = parser.parse_args()
    arguments.output = arguments.output.resolve()
    arguments.output.parent.mkdir(parents=True, exist_ok=True)
    with source_root(arguments.ref, [PROJECT.parent]) as (root, ref):
        run(root, arguments, ref)


@contextmanager
def source_root(ref, projects):
    if ref:
        ref = git("rev-parse", "--verify", ref + "^{commit}")
        archive = subprocess.check_output(["git", "archive", ref], cwd=ROOT)
        with tempfile.TemporaryDirectory(prefix="arch-behaviors-benchmark-") as directory:
            root = Path(directory)
            with tarfile.open(fileobj=io.BytesIO(archive)) as contents:
                contents.extractall(root, filter="data")
            for project in projects:
                shutil.copytree(ROOT / project, root / project,
                    ignore=shutil.ignore_patterns("bin", "obj"), dirs_exist_ok=True)
            yield root, ref
    else:
        yield ROOT, git("rev-parse", "HEAD") + "+working-tree"


if __name__ == "__main__":
    main()
