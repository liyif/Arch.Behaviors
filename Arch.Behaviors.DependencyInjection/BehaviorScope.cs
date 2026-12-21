#region

using Microsoft.Extensions.DependencyInjection;

#endregion

namespace Arch.Behaviors.DependencyInjection;

// DI tracks IDisposable instances in resolution order. A service first resolved during
// lazy Graph construction can therefore be disposed before its runtime. Close explicitly
// while the scoped provider is still usable. DI's later runtime Dispose is idempotent.
internal sealed class BehaviorScopeState {
    private enum Phase { New, Open, Closing, Closed }
    private Phase _phase;
    private readonly List<BehaviorRuntime> _runtimes = new();

    public void Open() {
        if (_phase != Phase.New)
            throw new InvalidOperationException("Only one behavior lifetime is allowed per DI scope.");
        _phase = Phase.Open;
    }

    public void RequireOpen() {
        if (_phase != Phase.Open)
            throw new InvalidOperationException("Use CreateBehaviorScope() or call BeginBehaviors() on the existing scope before resolving runtimes.");
    }

    public void Track(BehaviorRuntime runtime) {
        RequireOpen();
        _runtimes.Add(runtime);
    }

    public async ValueTask CloseAsync(bool asynchronous) {
        if (_phase == Phase.Closed) return;
        RequireOpen();
        // A lease or async-only behavior must veto closing the entire scope before any group changes.
        foreach (var runtime in _runtimes) runtime.EnsureCanDispose(asynchronous);
        _phase = Phase.Closing;
        List<Exception>? failures = null;
        for (int i = _runtimes.Count - 1; i >= 0; i--) {
            try {
                if (asynchronous) await _runtimes[i].DisposeAsync().ConfigureAwait(false);
                else _runtimes[i].Dispose();
            }
            catch (Exception error) { (failures ??= new()).Add(error); }
        }
        // A cleanup callback can change another group's state after the preflight.
        // Keep the service provider alive if any runtime refused to close.
        if (_runtimes.Any(runtime => !runtime.IsDisposed)) {
            _phase = Phase.Open;
            throw new AggregateException("Some runtimes are still open. Resolve outstanding leases or use DisposeAsync and retry.", failures!);
        }
        _phase = Phase.Closed;
        _runtimes.Clear();
        if (failures != null) throw new AggregateException("Behavior runtime cleanup failed.", failures);
    }

    public bool Closed => _phase == Phase.Closed;
}

/// <summary>Orders runtime cleanup before service cleanup. Use await using for async-only dependencies.</summary>
public sealed class BehaviorScope : IServiceScope, IAsyncDisposable {
    private readonly IServiceScope _scope;
    private readonly BehaviorScopeState _state;
    private readonly bool _ownsScope;

    internal BehaviorScope(IServiceScope scope, bool ownsScope) {
        _scope = scope;
        _ownsScope = ownsScope;
        _state = scope.ServiceProvider.GetRequiredService<BehaviorScopeState>();
        _state.Open();
    }

    public IServiceProvider ServiceProvider => _scope.ServiceProvider;

    public void Dispose() => CloseAsync(false).GetAwaiter().GetResult();
    public ValueTask DisposeAsync() => CloseAsync(true);

    private async ValueTask CloseAsync(bool asynchronous) {
        if (_state.Closed) return;
        Exception? failure = null;
        try { await _state.CloseAsync(asynchronous).ConfigureAwait(false); }
        catch (Exception error) when (_state.Closed) { failure = error; }

        if (_ownsScope) {
            try {
                if (asynchronous && _scope is IAsyncDisposable asyncScope)
                    await asyncScope.DisposeAsync().ConfigureAwait(false);
                else _scope.Dispose();
            }
            catch (Exception error) when (failure != null) {
                throw new AggregateException("Runtime and service cleanup failed.", failure, error);
            }
        }
        if (failure != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
