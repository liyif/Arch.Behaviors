#!/usr/bin/env python3
"""Pack and execute the net6 README example and independent net8/net10 consumers of the runtime and generator packages, including standard DI."""
import argparse
import hashlib
from html import escape
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import zipfile
import sys
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parent.parent
VERSION = ET.parse(ROOT / "Directory.Build.props").findtext("PropertyGroup/Version")

PACKAGES = ["Arch.Behaviors", "Arch.Behaviors.SourceGenerators"]

TEMPLATE = '''using Arch.Behaviors;
using Arch.Behaviors.Attributes;
using Arch.Core;
namespace ConsumerTemplates;
internal struct Position { public int X; }
public interface IValue<T> : IBehavior { ref T Value { get; } }
[Behavior]
public partial class ValueBehavior<T> : BehaviorBase, IValue<T> where T : struct {
    [FromComponent] private ComponentRef<T> _value;
    public ref T Value => ref _value.Value;
}
public abstract class ValueBase<T> : ValueBehavior<T> where T : struct {
    protected ValueBase(BehaviorBindingContext ctx) : base(ctx) { }
}
internal interface IHidden : IBehavior { int Number { get; } }
[Behavior(AutoRegister = false)]
internal sealed partial class HiddenBehavior : BehaviorBase, IHidden { public int Number => 3; }
public sealed class Options { public int Offset => 5; }
public sealed class ScopeProbe : IDisposable {
    public bool Disposed { get; private set; }
    public int Number => 2;
    public void Dispose() => Disposed = true;
}
[Behavior(AutoRegister = false)]
public abstract partial class BaseTemplate : BehaviorBase {
    [FromComponent] private ComponentRef<Position> _position;
    [FromBehavior] private IHidden _hidden;
    [FromService] private ScopeProbe _scope;
    [FromResource] private Options _options;
    protected int Read() => _position.Value.X + _hidden.Number + _scope.Number + _options.Offset;
    public ScopeProbe Scope => _scope;
    public static Entity Spawn(World world) => world.Create(new Position { X = 7 });
    public static BehaviorDescriptor HiddenDescriptor => HiddenBehavior.Descriptor;
}
'''

CONSUMER = '''using Arch.Behaviors;
using Arch.Behaviors.Attributes;
using Arch.Core;
using ConsumerTemplates;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;

var offline = true;
var backendAttempts = 0;
using var provider = new ServiceCollection().AddScoped<ScopeProbe>().AddScoped<Backend>(_ => {
    backendAttempts++;
    return offline ? throw new InvalidOperationException("Backend offline") : new Backend();
}).BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
using var scope = provider.CreateScope();
using var world = World.Create();
Check(BehaviorCatalog.Descriptors.Single().Type == typeof(HealthBehavior), "Only the closed proxy auto-registers");
BehaviorCatalog.Register(ValueBehavior<Mana>.Descriptor);
using (var values = new BehaviorRuntime(world)) {
    var target = world.Create(new Health(12), new Mana(8));
    using var lease = values.Borrow(target);
    Check(lease.GetBehavior<IValue<Health>>() is HealthBehavior && lease.GetBehavior<IValue<Health>>().Value.Amount == 12, "Proxy binding");
    Check(lease.GetBehavior<IValue<Mana>>() is ValueBehavior<Mana> && lease.GetBehavior<IValue<Mana>>().Value.Amount == 8, "Manual binding");
}
var entity = BaseTemplate.Spawn(world);
var archetype = world.GetArchetype(entity);
var scoped = scope.ServiceProvider.GetRequiredService<ScopeProbe>();
using var runtime = new BehaviorRuntime(world, initialPoolSize: 0, services: scope.ServiceProvider,
    resources: new Dictionary<Type, object> { [typeof(Options)] = new Options() },
    descriptors: [ReadingBehavior.Descriptor, BaseTemplate.HiddenDescriptor, HealthyEffect.Descriptor, RecoverableEffect.Descriptor, CollectorBehavior.Descriptor]);
Check(ReadingBehavior.Descriptor.SchemaVersion == 5 && BaseTemplate.Template.SchemaVersion == 2, "schema");
runtime.Explain(archetype);
Check(backendAttempts == 0, "Explain invoked provider");
runtime.Prepare(archetype, 1);
Check(backendAttempts == 1, "Initial provider attempts");
using (var lease = runtime.Borrow<IReading>(entity)) {
    Check(lease.GetBehavior<IReading>().Value == 17, "Hidden external template fields");
    Check(ReferenceEquals(((ReadingBehavior)lease.GetBehavior<IReading>()).Scope, scoped), "Scoped injection");
    Check(lease.GetBehaviors<IEffect>().Count == 1 && lease.GetBehavior<ICollector>().Count == 1, "Many isolation");
    Check(lease.GetBehaviorStatus<IEffect>() == BehaviorAvailability.Ambiguous && lease.TryGetBehavior<IEffect>() is null, "Frozen ambiguity");
}
Check(backendAttempts == 1, "Borrow implicitly retried");
offline = false;
var repair = runtime.RepairAsync(archetype).GetAwaiter().GetResult();
Check(repair.ReplacedCount == 1 && backendAttempts == 2, "Explicit repair");
using (var lease = runtime.Borrow<IReading>(entity)) {
    Check(lease.GetBehavior<ICollector>().Count == 2 && lease.GetBehaviors<IEffect>().Count == 2, "Recovered collections");
    Check(lease.GetBehaviorStatus<IEffect>() == BehaviorAvailability.Ambiguous, "Repair changed frozen selection");
}
for (var i = 0; i < 1000; i++) { using var lease = runtime.Borrow<IReading>(entity); _ = lease.GetBehavior<IReading>().Value; }
var before = GC.GetAllocatedBytesForCurrentThread();
for (var i = 0; i < 100000; i++) { using var lease = runtime.Borrow<IReading>(entity); _ = lease.GetBehavior<IReading>().Value; }
var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
Check(allocated == 0, "Warm borrow allocations");
using (var lease = runtime.Borrow(entity)) {
    lease.MoveTo(entity);
    Check(lease.GetBehavior<IReading>().Value == 17, "Entity binding");
}
for (int i = 1; i < 8193; i++) BaseTemplate.Spawn(world);
int visited = 0;
var traversal = runtime.ParallelForEach<IReading>(reading => {
    Check(reading.Value == 17, "Parallel binding");
    Interlocked.Increment(ref visited);
}, maxDegreeOfParallelism: 2);
Check(visited == 8193 && traversal.ProcessedEntityCount == visited && runtime.ActiveLeaseCount == 0, "Parallel traversal");
runtime.Dispose();
Check(!scoped.Disposed, "Runtime disposed caller scope");
scope.Dispose();
Check(scoped.Disposed, "Scope not disposed");
var asyncRuntime = new BehaviorRuntime(world, descriptors: [AsyncAsset.Descriptor], initialPoolSize: 0);
asyncRuntime.PrepareAsync(archetype, 1).GetAwaiter().GetResult();
using (var lease = asyncRuntime.Borrow<IAsyncAsset>(entity)) {
    Check(!asyncRuntime.TryBorrow<IAsyncAsset>(entity, out var unavailable, out var reason) && reason == BehaviorBorrowFailure.Busy, "Prepared async Busy");
    unavailable.Dispose();
}
asyncRuntime.DisposeAsync().GetAwaiter().GetResult();
Check(AsyncAsset.Cleaned == 1, "Async cleanup count");
Console.WriteLine(JsonSerializer.Serialize(new { status = "passed", allocated, backendAttempts, scopeDisposed = scoped.Disposed, asyncCleaned = AsyncAsset.Cleaned }));
static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
public readonly record struct Health(int Amount);
public readonly record struct Mana(int Amount);
[Behavior]
public sealed partial class HealthBehavior : ValueBase<Health> { }
public interface IReading : IBehavior { int Value { get; } }
[Behavior(AutoRegister = false)]
public sealed partial class ReadingBehavior : BaseTemplate, IReading { public int Value => Read(); }
public interface IEffect : IBehavior;
public interface IRecoverable : IBehavior;
public sealed class Backend;
[Behavior(AutoRegister = false)]
public sealed partial class HealthyEffect : BehaviorBase, IEffect;
[Behavior(AutoRegister = false)]
public sealed partial class RecoverableEffect : BehaviorBase, IEffect, IRecoverable { [FromService] private Backend _backend; }
public interface ICollector : IBehavior { int Count { get; } }
[Behavior(AutoRegister = false)]
public sealed partial class CollectorBehavior : BehaviorBase, ICollector {
    [FromBehavior] private IReadOnlyList<IEffect> _effects;
    public int Count => _effects.Count;
}
public interface IAsyncAsset : IBehavior;
[Behavior(AutoRegister = false)]
public sealed partial class AsyncAsset : BehaviorBase, IAsyncAsset, IAsyncDisposable {
    public static int Cleaned;
    public ValueTask DisposeAsync() { Cleaned++; return default; }
}
'''


DI_CONSUMER = '''using Arch.Behaviors;
using Arch.Behaviors.Attributes;
using Arch.Core;
using ConsumerTemplates;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;

using var world = World.Create();
var e = world.Create(new Tag());
await using var provider = new ServiceCollection().AddSingleton(world).AddScoped<ScopeProbe>()
    .AddSingleton(new BehaviorOptions<First> { InitialPoolSize = 2 })
    .AddScoped<BehaviorRuntime<First>>()
    .AddSingleton<BehaviorRuntime<Second>>()
    .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
var reader = provider.GetRequiredService<BehaviorRuntime<Second>>();
for (int match = 1; match <= 2; match++) {
    ScopeProbe stamp;
    Writer.Closed = 0;
    await using (var scope = provider.CreateAsyncScope()) {
        var sp = scope.ServiceProvider;
        var a = sp.GetRequiredService<BehaviorRuntime<First>>();
        var b = sp.GetRequiredService<BehaviorRuntime<Second>>();
        if (!ReferenceEquals(reader, b) || a.InitialPoolSize != 2 || b.InitialPoolSize != 1 ||
            a.Descriptors.Count != 2 || b.Descriptors.Count != 1) throw new Exception("Group configuration");
        for (int tick = 1; tick <= 3; tick++) {
            int expected = (match - 1) * 3 + tick;
            a.ForEach<IWriter>(x => x.Write());
            var report = b.ForEach<IReader>(x => { if (x.Read() != expected) throw new Exception("World data"); });
            if (report.ProcessedEntityCount != 1) throw new Exception("Missed tick");
        }
        stamp = sp.GetRequiredService<ScopeProbe>();
        if (stamp.Disposed || !ReferenceEquals(Writer.Stamp, stamp)) throw new Exception("Scoped identity");
    }
    if (!stamp.Disposed || Writer.Closed != 2 || !world.IsAlive(e)) throw new Exception("Cleanup ownership");
}
Console.WriteLine(JsonSerializer.Serialize(new { status = "passed", groups = 2, scopes = 2, ticks = 6 }));
public struct Tag { public int Value; }
public sealed class Second;
public interface IWriter : IBehavior { void Write(); }
public interface IReader : IBehavior { int Read(); }
[Behavior, BehaviorGroup<First>]
public sealed partial class Writer : BehaviorBase, IWriter, IDisposable {
    [FromService] private ScopeProbe _stamp;
    [FromComponent] private ComponentRef<Tag> _tag;
    public static ScopeProbe? Stamp;
    public static int Closed;
    public void Write() { _tag.Value.Value++; Stamp = _stamp; }
    public void Dispose() => Closed++;
}
[Behavior, BehaviorGroup<Second>]
public sealed partial class Reader : BehaviorBase, IReader {
    [FromComponent] private ComponentRef<Tag> _tag;
    public int Read() => _tag.Value.Value;
}'''


def verify_quick_start(output, config, cache, env):
    # Compile the actual README example with the default language version for net6.0.
    case = output / "quick-start"
    case.mkdir()
    example = (ROOT / "README.md").read_text().split("## Try it", 1)[1].split("```csharp\n", 1)[1].split("```", 1)[0]
    (case / "Program.cs").write_text(example)
    (case / "QuickStart.csproj").write_text(f"""<Project Sdk="Microsoft.NET.Sdk">
      <PropertyGroup>
        <TargetFramework>net6.0</TargetFramework>
        <OutputType>Exe</OutputType>
        <UseAppHost>false</UseAppHost>
        <Nullable>enable</Nullable>
      </PropertyGroup>
      <ItemGroup><PackageReference Include="Arch.Behaviors" Version="{VERSION}" /></ItemGroup>
    </Project>""")
    subprocess.run(["dotnet", "restore", "--configfile", str(config), "--packages", str(cache), "-v:q"],
                   cwd=case, env=env, check=True)
    subprocess.run(["dotnet", "build", "-c", "Release", "--no-restore", "-v:q"], cwd=case, env=env, check=True)
    lines = subprocess.check_output(["dotnet", "bin/Release/net6.0/QuickStart.dll"], cwd=case, env=env, text=True).splitlines()
    assert lines == ["94", "96", "98"], lines
    print("quick-start net6.0", lines, flush=True)
    return dict(kind="quick-start", framework="net6.0", status="passed", health=lines)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, help="New or empty output directory; an existing package cache is rejected")
    parser.add_argument("--arch-version", action="append", default=[],
                        help="Also run the packed runtime against this exact Arch version (repeatable)")
    arguments = parser.parse_args()
    for version in arguments.arch_version:
        if len(version.split(".")) != 3 or not all(part.isdecimal() for part in version.split(".")):
            parser.error("--arch-version expects a stable version such as 3.2.0")
    output = (arguments.output or Path(tempfile.mkdtemp(prefix="arch-behaviors-package-verification-"))).resolve()
    output.mkdir(parents=True, exist_ok=True)
    if any(output.iterdir()):
        raise ValueError(f"Choose a new or empty output directory to avoid stale NuGet packages: {output}")
    feed = output / "feed"
    feed.mkdir(exist_ok=True)
    env = os.environ.copy()
    env["DOTNET_TieredCompilation"] = "0"
    for project in PACKAGES:
        subprocess.run(["dotnet", "pack", f"{project}/{project}.csproj", "-c", "Release", "--no-restore", "-o", str(feed), "--verbosity", "quiet"], cwd=ROOT, env=env, check=True)
    layouts = []
    for name in PACKAGES:
        path = feed / f"{name}.{VERSION}.nupkg"
        with zipfile.ZipFile(path) as package:
            analyzers = [p for p in package.namelist() if p.startswith("analyzers/") and p.endswith(".dll")]
            libs = [p for p in package.namelist() if p.startswith("lib/") and p.endswith(".dll")]
            assert analyzers == ["analyzers/dotnet/cs/Arch.Behaviors.SourceGenerators.dll"], analyzers
            expected = {f"lib/{tfm}/{name}.dll" for tfm in ["net6.0", "net8.0", "net10.0"]} if name != "Arch.Behaviors.SourceGenerators" else set()
            assert set(libs) == expected, libs
            nuspec = package.read(next(p for p in package.namelist() if p.endswith(".nuspec"))).decode()
            assert "Microsoft.Extensions.DependencyInjection" not in nuspec
            metadata = ET.fromstring(nuspec).find("{*}metadata")
            assert metadata.findtext("{*}id") == name
            assert metadata.findtext("{*}version") == VERSION
            assert metadata.findtext("{*}license") == "MIT"
            assert metadata.find("{*}repository").get("type") == "git"
            for filename in ["LICENSE", "README.md"]:
                assert package.read(filename) == (ROOT / filename).read_bytes(), filename
        if name == "Arch.Behaviors":
            with zipfile.ZipFile(feed / f"{name}.{VERSION}.snupkg") as symbols:
                pdbs = {p for p in symbols.namelist() if p.endswith(".pdb")}
                assert pdbs == {p.replace(".dll", ".pdb") for p in libs}, pdbs
                assert symbols.testzip() is None
        layouts.append(dict(package=name, sha256=hashlib.sha256(path.read_bytes()).hexdigest(), analyzers=analyzers, libs=libs))
    # The standalone path compiles a fresh runtime ProjectReference, never a copied binary.
    snapshot = output / "source"
    snapshot.mkdir(exist_ok=True)
    for directory in ["Arch.Behaviors", "Arch.Behaviors.SourceGenerators"]:
        shutil.copytree(ROOT / directory, snapshot / directory, ignore=shutil.ignore_patterns("bin", "obj"), dirs_exist_ok=True)
    for filename in ["Directory.Build.props", "README.md", "LICENSE"]:
        shutil.copy2(ROOT / filename, snapshot / filename)
    dependencies = Path(env.get("NUGET_PACKAGES", Path.home() / ".nuget/packages")).resolve()
    config = output / "NuGet.Config"
    config.write_text(f'''<configuration><packageSources><clear />
      <add key="candidate" value="{escape(str(feed))}" />
      <add key="cached-dependencies" value="{escape(str(dependencies))}" />
    </packageSources></configuration>''')
    cache = output / "packages"
    results = [verify_quick_start(output, config, cache, env)]
    cases = [("runtime-package", None), ("standalone-generator", None), ("standard-di", None)]
    cases.extend(("runtime-package", version) for version in arguments.arch_version)
    for kind, arch_version in cases:
        for framework in ["net8.0", "net10.0"]:
            case = output / kind / framework
            if arch_version:
                case = case / arch_version
            template = case / "TemplateLibrary"
            consumer = case / "Consumer"
            template.mkdir(parents=True, exist_ok=True)
            consumer.mkdir(parents=True, exist_ok=True)
            if kind in ("runtime-package", "standard-di"):
                references = f'<PackageReference Include="Arch.Behaviors" Version="{VERSION}" />'
            else:
                runtime_project = escape(str(snapshot / "Arch.Behaviors/Arch.Behaviors.csproj"))
                references = f'<PackageReference Include="Arch.Behaviors.SourceGenerators" Version="{VERSION}" /><ProjectReference Include="{runtime_project}" />'
            if arch_version:
                references += f'<PackageReference Include="Arch" Version="[{arch_version}]" />'
            properties = f'<TargetFramework>{framework}</TargetFramework><LangVersion>latest</LangVersion><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable>'
            (template / "TemplateLibrary.csproj").write_text(f'<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>{properties}</PropertyGroup><ItemGroup>{references}</ItemGroup></Project>')
            template_source = TEMPLATE
            if kind == "standard-di":
                template_source += """public sealed class First;
public interface IExtra : IBehavior;
[Behavior, BehaviorGroup<First>]
public sealed partial class Extra : BehaviorBase, IExtra;
"""
            (template / "Template.cs").write_text(template_source)
            (consumer / "Consumer.csproj").write_text(f'''<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>{properties}<OutputType>Exe</OutputType><UseAppHost>false</UseAppHost></PropertyGroup>
              <ItemGroup>{references}<ProjectReference Include="../TemplateLibrary/TemplateLibrary.csproj" /><PackageReference Include="Microsoft.Extensions.DependencyInjection" Version="9.0.9" /></ItemGroup></Project>''')
            (consumer / "Program.cs").write_text(DI_CONSUMER if kind == "standard-di" else CONSUMER)
            project = consumer / "Consumer.csproj"
            log = case / "verification.log"
            try:
                with log.open("w") as stream:
                    subprocess.run(["dotnet", "restore", str(project), "--configfile", str(config), "--packages", str(cache), "--verbosity", "minimal"], cwd=output, env=env, check=True, stdout=stream, stderr=subprocess.STDOUT)
                    subprocess.run(["dotnet", "run", "--project", str(project), "-c", "Release", "--no-restore"], cwd=output, env=env, check=True, stdout=stream, stderr=subprocess.STDOUT)
            except subprocess.CalledProcessError:
                print(log.read_text(), file=sys.stderr)
                raise
            result = json.loads(next(line for line in reversed(log.read_text().splitlines()) if line.startswith('{"status"')))
            assets = json.loads((consumer / "obj/project.assets.json").read_text())
            resolved = next(key.split("/")[1] for key in assets["libraries"] if key.startswith("Arch/"))
            if arch_version:
                assert resolved == arch_version
            results.append(dict(kind=kind, framework=framework, arch=resolved, **result))
            print(kind, framework, "Arch", resolved, result, flush=True)
    for layout in layouts:
        name = layout["package"].lower()
        cached = cache / name / VERSION / f"{name}.{VERSION}.nupkg"
        assert hashlib.sha256(cached.read_bytes()).hexdigest() == layout["sha256"], "Consumer restored a different package"
    (output / "verification.json").write_text(json.dumps(dict(layouts=layouts, consumers=results), indent=2) + "\n")
    print(f"Package verification: {output}")


if __name__ == "__main__":
    main()
