#region

using Arch.Core;
using System.ComponentModel;
using System.Reflection;

#endregion

namespace Arch.Behaviors;

/// <summary>Generated graph protocol. Business code should depend on a contract instead.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public interface IBehaviorInstance : IBehavior {
    void BindComponents(ref Chunk chunk);
    void ResolveExternalDependencies();
    void ConnectBehaviors(BehaviorGraph graph);
}

/// <summary>Second connection phase for consumers with embedded behavior values.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public interface IBehaviorValueConsumer {
    void ConnectValues(BehaviorGraph graph);
}

/// <summary>Generated binders must update the field itself, including its private component references.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class BehaviorValue {
    public static void Bind<T>(ref T value, ref Chunk chunk) {
        if (typeof(T).IsValueType) Cache<T>.Bind(ref value, ref chunk);
    }

    public static void BindNullable<T>(ref T? value, ref Chunk chunk) where T : struct {
        if (value is not T copy) return;
        Cache<T>.Bind(ref copy, ref chunk);
        value = copy;
    }

    private delegate void Binder<T>(ref T value, ref Chunk chunk);

    // User constraints name only the business interface. Close the stronger constraint
    // once so the generated struct's explicit implementation runs without boxing.
    private static class Cache<T> {
        internal static readonly Binder<T> Bind = typeof(BehaviorValue)
            .GetMethod(nameof(BindInstance), BindingFlags.NonPublic | BindingFlags.Static)!
            .MakeGenericMethod(typeof(T)).CreateDelegate<Binder<T>>();
    }

    private static void BindInstance<T>(ref T value, ref Chunk chunk) where T : struct, IBehaviorInstance =>
        value.BindComponents(ref chunk);
}
