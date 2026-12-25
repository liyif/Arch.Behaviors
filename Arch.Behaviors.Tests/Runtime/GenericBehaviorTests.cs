#region

using Arch.Behaviors.Attributes;
using Arch.Core;
using FluentAssertions;
using Xunit;

#endregion

namespace Arch.Behaviors.Tests.Runtime;

internal sealed class SpecializationGroup;
internal interface ILeaf : IBehavior { int Add(); }
internal interface IAliasLeaf : IBehavior;
internal interface IBranch : IBehavior { int Add(); }
internal interface IRootValue : IBehavior { int Add(); }
internal interface IOptionalLeaf : IBehavior { bool Present { get; } }
internal interface IStructLeaf : IBehavior { bool Present { get; } void Add(); }
internal interface IClassLeaf : IBehavior { ILeaf? Value { get; } }
internal interface ILeafView : IBehavior { ILeaf? Single { get; } ILeaf[] All { get; } }
internal sealed record Increment(int Amount);

[Behavior, BehaviorGroup<SpecializationGroup>]
internal partial struct ValueLeaf : ILeaf, IAliasLeaf {
    [FromComponent] private ComponentRef<ComponentA> _component;
    [FromService] private Increment _step;
    [FromBehavior] private IRootValue? _cycle;
    private int _calls;
    public int Add() {
        _component.Value.V += _step.Amount;
        return _cycle is null ? -1 : ++_calls;
    }
}

[Behavior(AutoRegister = false), BehaviorPriority(1)]
internal sealed partial class ReferenceLeaf : BehaviorBase, ILeaf {
    public int Add() => 100;
}

[Behavior, BehaviorGroup<SpecializationGroup>]
internal partial struct BranchValue<T> : IBranch where T : struct, ILeaf {
    [FromBehavior] private T _leaf;
    public int Add() => _leaf.Add();
}

[Behavior, BehaviorGroup<SpecializationGroup>]
internal sealed partial class RootValue<TBranch, TLeaf> : BehaviorBase, IRootValue
    where TBranch : IBranch where TLeaf : struct, ILeaf {
    [FromBehavior] private TBranch _branch;
    [FromBehavior] private TLeaf _leaf;
    [FromService] private Increment _step;
    public int Add() => _branch.Add() + _leaf.Add() + _step.Amount;
}

[Behavior, BehaviorGroup<SpecializationGroup>]
internal sealed partial class OptionalLeaf<T> : BehaviorBase, IOptionalLeaf where T : ILeaf {
    [FromBehavior] private T? _value;
    public bool Present => _value is not null;
}

[Behavior, BehaviorGroup<SpecializationGroup>]
internal partial struct StructLeaf<T> : IStructLeaf where T : struct, ILeaf {
    [FromBehavior] private T? _value;
    public bool Present => _value.HasValue;
    public void Add() => _value?.Add();
}

[Behavior(AutoRegister = false)]
internal sealed partial class ClassLeaf<T> : BehaviorBase, IClassLeaf where T : class, ILeaf {
    [FromBehavior] private T? _value;
    public ILeaf? Value => _value;
}

[Behavior, BehaviorGroup<SpecializationGroup>]
internal partial struct LeafView : ILeafView {
    [FromBehavior] private ILeaf? _single;
    [FromBehavior] private ILeaf[] _all;
    public ILeaf? Single => _single;
    public ILeaf[] All => _all;
}

internal interface ILoopA : IBehavior;
internal interface ILoopB : IBehavior;

[Behavior(AutoRegister = false)]
internal sealed partial class LoopA<T> : BehaviorBase, ILoopA where T : ILoopB {
    [FromBehavior] private T _other;
    public T Other => _other;
}

[Behavior(AutoRegister = false)]
internal sealed partial class LoopB<T> : BehaviorBase, ILoopB where T : ILoopA {
    [FromBehavior] private T _other;
    public T Other => _other;
}

public class GenericBehaviorTests {
    private sealed class Steps : IServiceProvider {
        public int Calls;
        public object? GetService(Type type) {
            Assert.Equal(typeof(Increment), type);
            Calls++;
            return new Increment(1);
        }
    }

    [Fact]
    public void Group_closes_once_and_preserves_box_and_nested_values_across_chunks() {
        using var world = World.Create();
        var a = world.Create(new ComponentA());
        Entity b;
        do b = world.Create(new ComponentA()); while (world.GetEntityData(b).Slot.ChunkIndex == 0);
        var steps = new Steps();
        using var runtime = new BehaviorRuntime<SpecializationGroup>(world, steps);
        runtime.Descriptors.Count(x => x.Type == typeof(RootValue<,>)).Should().Be(1);
        var plan = runtime.Explain(world.GetArchetype(a));
        plan.StaticIssues.Should().BeEmpty();
        steps.Calls.Should().Be(0);
        using var lease = runtime.Borrow<IRootValue>(a);
        var root = lease.GetBehavior<IRootValue>();
        root.Should().BeOfType<RootValue<BranchValue<ValueLeaf>, ValueLeaf>>();
        var box = lease.GetBehavior<ILeaf>();
        var view = lease.GetBehavior<ILeafView>();
        Assert.Same(box, lease.GetBehavior<IAliasLeaf>());
        Assert.Same(box, view.Single);
        Assert.Same(box, view.All.Single());
        Assert.Same(box, lease.GetBehaviors<ILeaf>().Single());
        Assert.Same(box, box.Binding.Graph.Behaviors.Single(x => x is ValueLeaf));
        Assert.Equal(1, box.Add());
        for (var i = 1; i <= 3; i++) {
            lease.MoveTo(i == 2 ? b : a);
            Assert.Equal(i + 1, box.Add());
            Assert.Equal(2 * i + 1, root.Add());
            lease.GetBehavior<IStructLeaf>().Add();
        }
        Assert.Equal(9, world.Get<ComponentA>(a).V);
        Assert.Equal(4, world.Get<ComponentA>(b).V);
        steps.Calls.Should().Be(2);
    }

    [Fact]
    public void Winner_is_frozen_before_constraints_and_many_keeps_both_kinds() {
        using var world = World.Create();
        var e = world.Create(new ComponentA());
        using var runtime = new BehaviorRuntime(world, [
            ClassLeaf.Descriptor, StructLeaf.Descriptor, OptionalLeaf.Descriptor, LeafView.Descriptor,
            ValueLeaf.Descriptor, ReferenceLeaf.Descriptor with { RequiredComponents = [RegisteredType.FromComponent<ComponentA>()] }
        ], services: new Steps());
        var issue = runtime.Explain(world.GetArchetype(e)).StaticIssues.Should().ContainSingle().Which;
        Assert.Equal(BehaviorIssueKind.GenericClosure, issue.Kind);
        Assert.Equal(typeof(ReferenceLeaf), issue.ProviderType);
        Assert.Equal(typeof(StructLeaf<>), issue.ImplementationType);
        Assert.Equal("T", issue.TypeParameter);
        using var lease = runtime.Borrow(e);
        Assert.Equal(BehaviorAvailability.Unavailable, lease.GetBehaviorStatus<IStructLeaf>());
        var view = lease.GetBehavior<ILeafView>();
        Assert.IsType<ReferenceLeaf>(view.Single);
        Assert.Same(view.Single, lease.GetBehavior<IClassLeaf>().Value);
        Assert.IsType<OptionalLeaf<ReferenceLeaf>>(lease.GetBehavior<IOptionalLeaf>());
        Assert.Collection(view.All, v => Assert.IsType<ValueLeaf>(v), v => Assert.Same(view.Single, v));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Only_interface_constraint_falls_back_to_null_when_missing_or_ambiguous(bool ambiguous) {
        using var world = World.Create();
        var e = world.Create(new ComponentA());
        var descriptors = new List<BehaviorDescriptor> {
            OptionalLeaf.Descriptor, ClassLeaf.Descriptor, StructLeaf.Descriptor, BranchValue.Descriptor
        };
        if (ambiguous) {
            descriptors.Add(ValueLeaf.Descriptor);
            descriptors.Add(ReferenceLeaf.Descriptor with { Priority = 0, RequiredComponents = [RegisteredType.FromComponent<ComponentA>()] });
        }
        using var runtime = new BehaviorRuntime(world, descriptors, services: new Steps());
        using var lease = runtime.Borrow(e);
        var optional = Assert.IsType<OptionalLeaf<ILeaf>>(lease.GetBehavior<IOptionalLeaf>());
        Assert.False(optional.Present);
        Assert.Equal(BehaviorAvailability.Unavailable, lease.GetBehaviorStatus<IStructLeaf>());
        Assert.Equal(BehaviorAvailability.Unavailable, lease.GetBehaviorStatus<IClassLeaf>());
        Assert.Equal(ambiguous ? BehaviorAvailability.Unavailable : BehaviorAvailability.Missing, lease.GetBehaviorStatus<IBranch>());
    }

    [Fact]
    public async Task Optional_value_layout_controls_propagation_and_repair_reuses_the_plan() {
        using var world = World.Create();
        var entity = world.Create(new ComponentA());
        var archetype = world.GetArchetype(entity);
        var leaf = ValueLeaf.Descriptor;
        var attempts = 0;
        using var runtime = new BehaviorRuntime(world, [
            OptionalLeaf.Descriptor, StructLeaf.Descriptor, LeafView.Descriptor,
            leaf with { Factory = b => ++attempts == 1 ? throw new Exception("transient") : leaf.Factory(b) }
        ], initialPoolSize: 0, services: new Steps());
        var plan = runtime.Explain(archetype);
        Assert.Equal(0, attempts);
        Assert.Equal(typeof(OptionalLeaf<ValueLeaf>), Assert.Single(plan.StrongDependencies).ConsumerType);
        var preparation = runtime.Prepare(archetype, 2);
        Assert.Equal(BehaviorAvailability.Unavailable, preparation.Graphs[0].GetBehaviorStatus<IOptionalLeaf>());
        Assert.Equal(BehaviorAvailability.Ready, preparation.Graphs[1].GetBehaviorStatus<IOptionalLeaf>());
        using (var first = runtime.Borrow(entity)) {
            Assert.Null(first.GetBehavior<ILeafView>().Single);
            Assert.Empty(first.GetBehavior<ILeafView>().All);
            Assert.False(first.GetBehavior<IStructLeaf>().Present);
            first.GetBehavior<IStructLeaf>().Add();
        }
        await runtime.RepairAsync(archetype);
        Assert.Same(plan, runtime.Explain(archetype));
        Assert.Equal(3, attempts);
        Assert.All(runtime.GetPool(archetype).AssemblyReports, report => {
            Assert.Contains(typeof(OptionalLeaf<ValueLeaf>), report.ReadyImplementations);
            Assert.Contains(typeof(StructLeaf<ValueLeaf>), report.ReadyImplementations);
        });
    }

    [Fact]
    public void Failed_class_stays_selected_and_both_optional_forms_receive_null() {
        using var world = World.Create();
        using var runtime = new BehaviorRuntime(world, [OptionalLeaf.Descriptor, ClassLeaf.Descriptor,
            ReferenceLeaf.Descriptor with { Factory = _ => throw new Exception() }]);
        using var lease = runtime.Borrow(world.Create(new ComponentA()));
        Assert.False(Assert.IsType<OptionalLeaf<ReferenceLeaf>>(lease.GetBehavior<IOptionalLeaf>()).Present);
        Assert.Null(Assert.IsType<ClassLeaf<ReferenceLeaf>>(lease.GetBehavior<IClassLeaf>()).Value);
    }

    [Fact]
    public void Generic_cycle_is_local_and_does_not_prevent_reference_cycles() {
        using var world = World.Create();
        var e = world.Create(new ComponentA());
        using var runtime = new BehaviorRuntime(world, [
            LoopA.Descriptor, LoopB.Descriptor, RootValue.Descriptor, BranchValue.Descriptor, ValueLeaf.Descriptor
        ], services: new Steps());
        var plan = runtime.Explain(world.GetArchetype(e));
        Assert.Contains(plan.StaticIssues, x => x.ClosureFailure?.Contains("Recursive") == true);
        using var lease = runtime.Borrow<IRootValue>(e);
        Assert.Equal(BehaviorAvailability.Unavailable, lease.GetBehaviorStatus<ILoopA>());
        Assert.Equal(BehaviorAvailability.Unavailable, lease.GetBehaviorStatus<ILoopB>());
        Assert.Equal(3, lease.GetBehavior<IRootValue>().Add());
    }

    [Fact]
    public void One_runtime_specializes_per_archetype_and_does_not_mutate_the_registration() {
        using var world = World.Create();
        var withLeaf = world.Create(new ComponentA());
        var withoutLeaf = world.Create(new ComponentB());
        using var runtime = new BehaviorRuntime(world, [ValueLeaf.Descriptor, OptionalLeaf.Descriptor], services: new Steps());
        using var a = runtime.Borrow(withLeaf);
        using var b = runtime.Borrow(withoutLeaf);
        Assert.True(Assert.IsType<OptionalLeaf<ValueLeaf>>(a.GetBehavior<IOptionalLeaf>()).Present);
        Assert.False(Assert.IsType<OptionalLeaf<ILeaf>>(b.GetBehavior<IOptionalLeaf>()).Present);
        Assert.Equal(typeof(OptionalLeaf<>), runtime.Descriptors[1].Type);
    }

    [Fact]
    public void Warm_chunk_and_index_changes_do_not_allocate_or_rebox_values() {
        using var world = World.Create();
        var entity = world.Create(new ComponentA());
        while (world.GetArchetype(entity).ChunkCount < 2) world.Create(new ComponentA());
        using var runtime = new BehaviorRuntime<SpecializationGroup>(world, new Steps());
        using var lease = runtime.Borrow(entity);
        var root = lease.GetBehavior<IRootValue>();
        for (int i = 0; i < 100; i++) {
            lease.BindChunk(i % 2);
            root.Add();
        }
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++) {
            lease.BindChunk(i % 2);
            lease.MoveToIndex(0);
            root.Add();
        }
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void Prepared_serial_and_parallel_passes_bind_all_copies() {
        using var world = World.Create();
        var entities = Enumerable.Range(0, 8193).Select(_ => world.Create(new ComponentA())).ToArray();
        using var runtime = new BehaviorRuntime<SpecializationGroup>(world, new Steps());
        runtime.Prepare(world.GetArchetype(entities[0]), 3).ThrowIfIncomplete();
        runtime.ForEach<IRootValue>(static root => root.Add());
        runtime.ParallelForEach<IRootValue>(static root => root.Add(), 3);
        foreach (var entity in entities) Assert.Equal(4, world.Get<ComponentA>(entity).V);
    }
}
