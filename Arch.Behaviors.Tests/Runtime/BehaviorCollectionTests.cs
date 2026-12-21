#region

using Arch.Behaviors.Attributes;
using Arch.Core;
using FluentAssertions;
using Xunit;

#endregion

namespace Arch.Behaviors.Tests.Runtime;

public class BehaviorCollectionTests {
    [Fact]
    public void Many_views_are_cached_readonly_and_each_array_field_is_independent() {
        using var world = World.Create();
        var runtime = new BehaviorRuntime(world, descriptors: [ManyViewBehavior.Descriptor], initialPoolSize: 1);
        var entity = world.Create();
        using var lease = runtime.Borrow(entity);
        var behavior = (ManyViewBehavior)lease.GetBehavior<IManyView>();
        var view = lease.GetBehaviors<IManyView>();
        view.Should().BeSameAs(lease.GetBehaviors<IManyView>());
        view.Should().BeSameAs(behavior.List).And.BeSameAs(behavior.Enumerable);
        view.Should().ContainSingle().Which.Should().BeSameAs(behavior);
        Action mutate = () => ((IList<IManyView>)view).Clear();
        mutate.Should().Throw<NotSupportedException>();
        ((ICollection<IManyView>)view).IsReadOnly.Should().BeTrue();
        Action replace = () => ((IList<IManyView>)view)[0] = null!;
        replace.Should().Throw<NotSupportedException>();
        Action replaceUntyped = () => ((System.Collections.IList)view)[0] = null;
        replaceUntyped.Should().Throw<NotSupportedException>();
        IReadOnlyList<IBehavior> covariant = view;
        covariant.Count.Should().Be(1);
        covariant[0].Should().BeSameAs(behavior);
        var untyped = lease.GetBehaviors(BehaviorContract<IManyView>.Id);
        untyped.Count.Should().Be(1);
        untyped[0].Should().BeSameAs(behavior);
        Action mutateUntyped = () => ((IList<IBehavior>)untyped).Clear();
        mutateUntyped.Should().Throw<NotSupportedException>();
        behavior.Array1.Should().NotBeSameAs(behavior.Array2);
        behavior.Array1[0] = null!;
        behavior.Array2[0].Should().BeSameAs(behavior);
        view[0].Should().BeSameAs(behavior);
        for (var i = 0; i < 10000; i++) lease.GetBehaviors<IManyView>();
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 100000; i++) lease.GetBehaviors<IManyView>();
        (GC.GetAllocatedBytesForCurrentThread() - before).Should().Be(0);
    }

    [Fact]
    public void Explicit_metadata_cannot_substitute_a_mutable_or_array_capturing_collection_factory() {
        using var world = World.Create();
        var descriptor = ManyViewBehavior.Descriptor;
        var called = false;
        descriptor.Contracts[0].CollectionFactory = values => { called = true; return values; };
        Action configure = () => new BehaviorRuntime(world, descriptors: [descriptor]);
        configure.Should().Throw<ArgumentException>().WithMessage("*canonical*collection*");
        called.Should().BeFalse();
    }

    [Fact]
    public void Binding_tracks_borrow_return_and_rebinds_component_and_entity_access() {
        using var world = World.Create();
        using var runtime = new BehaviorRuntime(world, descriptors: [ComponentValueBehavior.Descriptor], initialPoolSize: 1);
        var entity = world.Create(new ComponentA { V = 7 });
        var archetype = world.GetEntityData(entity).Archetype;
        var lease = runtime.Borrow(archetype);
        var behavior = lease.GetBehavior<IComponentValue>();
        behavior.Binding.IsBound.Should().BeFalse();
        lease.MoveToIndex(1);
        lease.BindChunk(0);
        behavior.Binding.EntityIndex.Should().Be(0);
        behavior.Binding.IsBound.Should().BeTrue();
        behavior.Binding.Entity.Should().Be(entity);
        behavior.V.Should().Be(7);
        lease.Dispose();
        behavior.Binding.IsBound.Should().BeFalse();
        using var fresh = runtime.Borrow(archetype);
        fresh.MoveTo(entity);
        fresh.GetBehavior<IComponentValue>().V.Should().Be(7);
        fresh.GetBehavior<IComponentValue>().Binding.Entity.Should().Be(entity);
    }
}

internal interface IManyView : IBehavior;
[Behavior(AutoRegister = false)]
internal sealed partial class ManyViewBehavior : BehaviorBase, IManyView {
    [FromBehavior] private IReadOnlyList<IManyView> _list;
    [FromBehavior] private IEnumerable<IManyView> _enumerable;
    [FromBehavior] private IManyView[] _array1;
    [FromBehavior] private IManyView[] _array2;
    public IReadOnlyList<IManyView> List => _list;
    public IEnumerable<IManyView> Enumerable => _enumerable;
    public IManyView[] Array1 => _array1;
    public IManyView[] Array2 => _array2;
}
