#region

using Arch.Behaviors;
using Arch.Behaviors.DependencyInjection;
using Arch.Core;
using Microsoft.Extensions.DependencyInjection.Extensions;

#endregion

namespace Microsoft.Extensions.DependencyInjection;

public static class BehaviorServiceCollectionExtensions {
    /// <summary>Registers the default runtime for use within a BehaviorScope.</summary>
    public static IServiceCollection AddBehaviors(this IServiceCollection services, Action<BehaviorOptions>? configure = null) =>
        Register(services, configure, static (world, o) =>
            new BehaviorRuntime(world, o.Resources, o.Descriptors, o.InitialPoolSize, o.Services));

    /// <summary>Registers a separate runtime for this marker type. Each group has independent plans and pools.</summary>
    public static IServiceCollection AddBehaviors<TGroup>(this IServiceCollection services, Action<BehaviorOptions>? configure = null) =>
        Register(services, configure, static (world, o) =>
            new BehaviorRuntime<TGroup>(world, o.Resources, o.Descriptors, o.InitialPoolSize, o.Services));

    private static IServiceCollection Register<TRuntime>(IServiceCollection services, Action<BehaviorOptions>? configure,
        Func<World, BehaviorOptions, TRuntime> create) where TRuntime : BehaviorRuntime {
        ArgumentNullException.ThrowIfNull(services);
        if (services.Any(d => d.ServiceType == typeof(TRuntime)))
            throw new InvalidOperationException($"A registration for {typeof(TRuntime)} already exists.");
        services.TryAddScoped<BehaviorScopeState>();
        return services.AddScoped(sp => {
            var state = sp.GetRequiredService<BehaviorScopeState>();
            state.RequireOpen();
            var options = new BehaviorOptions(sp);
            configure?.Invoke(options);
            var world = options.World ?? sp.GetRequiredService<World>();
            var runtime = create(world, options);
            state.Track(runtime);
            return runtime;
        });
    }

    /// <summary>Creates a DI scope that closes all used runtimes before disposing its services.</summary>
    public static BehaviorScope CreateBehaviorScope(this IServiceProvider provider) {
        ArgumentNullException.ThrowIfNull(provider);
        var scope = provider.CreateScope();
        try { return new BehaviorScope(scope, ownsScope: true); }
        catch { scope.Dispose(); throw; }
    }

    /// <summary>Begins ordered runtime ownership inside an existing scope. Dispose this handle before the outer scope.</summary>
    public static BehaviorScope BeginBehaviors(this IServiceScope scope) {
        ArgumentNullException.ThrowIfNull(scope);
        return new BehaviorScope(scope, ownsScope: false);
    }
}
