using Arch.Behaviors.Attributes;
using Arch.Core;

namespace Arch.Behaviors.Sample;

internal static class AsyncLifetimeDemo {
    public static async Task RunAsync() {
        using var world = World.Create();
        var cleanup = new AssetCleanupLog();
        await using (var runtime = new BehaviorRuntime(world, descriptors: [AsyncAssetBehavior.Descriptor], initialPoolSize: 0,
            resources: new Dictionary<Type, object> { [typeof(AssetCleanupLog)] = cleanup })) {
            var actor = world.Create();
            var borrowed = runtime.TryBorrow<IAsset>(actor, out var unavailable, out var reason);
            unavailable.Dispose();
            SampleOutput.Verify(!borrowed && reason == BehaviorBorrowFailure.AsyncPreparationRequired,
                "An async-only plan asks for explicit async preparation before constructing objects");
            var prepared = await runtime.PrepareAsync(world.GetEntityData(actor).Archetype, 1);
            prepared.RequireReady<IAsset>().ThrowIfIncomplete();
            UsePrepared(runtime, actor);
            SampleOutput.Verify(cleanup.Completed == 0, "Returning a lease does not dispose the pooled asset behavior");
        }
        SampleOutput.Verify(cleanup.Completed == 1, "Awaiting Runtime disposal completes owned behavior cleanup exactly once");
    }

    // A lease stays within this synchronous scope; no ref struct crosses an await.
    private static void UsePrepared(BehaviorRuntime runtime, Entity actor) {
        using var active = runtime.Borrow<IAsset>(actor);
        SampleOutput.Verify(active.GetBehavior<IAsset>().ByteCount == 3, "Prepared async-only graphs can be borrowed synchronously");
        var borrowed = runtime.TryBorrow<IAsset>(actor, out var busy, out var reason);
        busy.Dispose();
        SampleOutput.Verify(!borrowed && reason == BehaviorBorrowFailure.Busy,
            "An already prepared capability held by another lease is Busy");
    }
}

internal sealed class AssetCleanupLog { public int Completed; }
internal interface IAsset : IBehavior { long ByteCount { get; } }
[Behavior(AutoRegister = false)]
internal sealed partial class AsyncAssetBehavior : BehaviorBase, IAsset, IAsyncDisposable {
    private readonly MemoryStream _payload = new([1, 2, 3]);
    [FromResource] private AssetCleanupLog? _cleanup;
    public long ByteCount => _payload.Length;
    public async ValueTask DisposeAsync() {
        await _payload.DisposeAsync();
        // Cleanup must tolerate a behavior whose external fields were never assigned.
        if (_cleanup is not null) _cleanup.Completed++;
    }
}
