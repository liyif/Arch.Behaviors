using System.Collections.Immutable;
using Xunit;

namespace Arch.Bean.SourceGenerators.Tests;

/// <summary>
/// Unit tests for <see cref="EquatableArray{T}"/>. The type wraps an <see cref="ImmutableArray{T}"/>
/// with structural equality; incremental generator caching depends on this equality being
/// correct, so these tests act as a guard on the equality contract.
/// </summary>
public class EquatableArrayTests {
    [Fact]
    public void Empty_is_default_and_zero_count() {
        Assert.Equal(0, EquatableArray<int>.Empty.Count);
        Assert.True(((object)EquatableArray<int>.Empty).Equals(EquatableArray<int>.Empty));
    }

    [Fact]
    public void Two_arrays_with_same_elements_are_equal() {
        var a = new[] { 1, 2, 3 }.ToEquatableArray();
        var b = new[] { 1, 2, 3 }.ToEquatableArray();
        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void Two_arrays_in_different_order_are_not_equal() {
        var a = new[] { 1, 2, 3 }.ToEquatableArray();
        var b = new[] { 3, 2, 1 }.ToEquatableArray();
        Assert.NotEqual(a, b);
    }

    [Fact]
    public void Different_lengths_are_not_equal() {
        var a = new[] { 1, 2, 3 }.ToEquatableArray();
        var b = new[] { 1, 2 }.ToEquatableArray();
        Assert.NotEqual(a, b);
    }

    [Fact]
    public void Equals_returns_false_when_other_is_null_or_wrong_type() {
        var a = new[] { 1, 2, 3 }.ToEquatableArray();
        Assert.False(a.Equals(null));
        Assert.False(a.Equals("not an array"));
    }

    [Fact]
    public void Indexer_returns_element_at_position() {
        var a = new[] { "x", "y", "z" }.ToEquatableArray();
        Assert.Equal("x", a[0]);
        Assert.Equal("y", a[1]);
        Assert.Equal("z", a[2]);
    }

    [Fact]
    public void GetEnumerator_walks_in_order() {
        var a = new[] { 1, 2, 3 }.ToEquatableArray();
        var gathered = new System.Collections.Generic.List<int>();
        foreach (var v in a) gathered.Add(v);
        Assert.Equal(new[] { 1, 2, 3 }, gathered);
    }

    [Fact]
    public void String_arrays_compare_for_beanmodels_via_used_string_element_type() {
        var a = new[] { "a", "b", "c" }.ToEquatableArray();
        var b = new[] { "a", "b", "c" }.ToEquatableArray();
        Assert.True(a.Equals(b));
    }

    [Fact]
    public void Empty_default_array_is_equal_to_empty_property() {
        var undefault = new int[0].ToEquatableArray();
        Assert.Equal(EquatableArray<int>.Empty, undefault);
    }

    [Fact]
    public void Hash_code_changes_with_element() {
        var first = new[] { 1, 2, 3 }.ToEquatableArray();
        var changed = new[] { 1, 2, 4 }.ToEquatableArray();
        Assert.NotEqual(first.GetHashCode(), changed.GetHashCode());
    }
}