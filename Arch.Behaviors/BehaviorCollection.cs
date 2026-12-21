#region usings

using System.Collections.ObjectModel;

#endregion

namespace Arch.Behaviors;

/// <summary>A cached readonly view with direct array access on the injected interface.</summary>
internal sealed class BehaviorCollection<T> : ReadOnlyCollection<T>, IReadOnlyList<T> {
    private readonly T[] _items;

    internal BehaviorCollection(T[] items) : base(items) {
        _items = items;
    }

    // Reimplement IReadOnlyList so hot Count/index reads do not dispatch through the base IList.
    public new int Count => _items.Length;
    public new T this[int index] => _items[index];
}
