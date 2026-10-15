// EquatableArray.cs

using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace Arch.Behaviors.SourceGenerators;

/// <summary>
/// A thin wrapper over <see cref="ImmutableArray{T}"/> that provides structural equality, so models
/// containing it participate correctly in incremental-generator caching.
/// </summary>
internal readonly struct EquatableArray<T>(ImmutableArray<T> array)
    : IEquatable<EquatableArray<T>>, IReadOnlyList<T>
    where T : IEquatable<T> {
    private readonly ImmutableArray<T> _array = array;

    public int Count => _array.IsDefault ? 0 : _array.Length;
    public T this[int index] => _array[index];

    public bool Equals(EquatableArray<T> other) {
        if (_array.IsDefault) return other._array.IsDefault;
        if (other._array.IsDefault) return false;
        if (_array.Length != other._array.Length) return false;
        for (var i = 0; i < _array.Length; i++)
            if (!_array[i].Equals(other._array[i]))
                return false;
        return true;
    }

    public override bool Equals(object? obj) => obj is EquatableArray<T> other && Equals(other);

    public override int GetHashCode() {
        if (_array.IsDefault) return 0;
        var hash = 17;
        foreach (var item in _array) hash = hash * 31 + item.GetHashCode();
        return hash;
    }

    public IEnumerator<T> GetEnumerator() =>
        (_array.IsDefault ? ImmutableArray<T>.Empty : _array).AsEnumerable().GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public static EquatableArray<T> Empty => new(ImmutableArray<T>.Empty);
}

internal static class EquatableArrayExtensions {
    public static EquatableArray<T> ToEquatableArray<T>(this IEnumerable<T> source)
        where T : IEquatable<T> => new(source.ToImmutableArray());
}
