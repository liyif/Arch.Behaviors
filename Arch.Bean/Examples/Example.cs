#region

using Arch.Bean.Attributes;
using Arch.Core;
using System.Runtime.CompilerServices;

#endregion

// Authoring shape per ADR 0004 §6/§8. The `[Bean]` classes below carry only
// what the author writes: `[Bean]` + `[Require]` + `[Component]`/`[Autowired]`
// fields + domain members. The `#region Generated Boilerplate` blocks are
// what the Arch.Bean source generator would emit into each impl — ctors,
// Bind/Relocate/Wire overrides, Context plumbing. They are hand-written here
// so the example compiles and runs without the generator.

namespace Arch.Bean.Examples;

internal struct TilePosition {
    public int X, Y;
}

internal struct EntityPosition {
    public double X, Y;
}

internal interface IGridPositionBean : IBean {
    public int X { get; set; }
    public int Y { get; set; }

    public int Distance(IGridPositionBean position) {
        return Math.Abs(X - position.X) + Math.Abs(Y - position.Y);
    }
}

[Bean]
[Require(typeof(TilePosition))]
internal sealed class GridPositionBeanTilePositionImplemented : BeanBase, IGridPositionBean {
    [Component] private Ref<TilePosition> _position;

    public int X {
        get => _position.Value.X;
        set => _position.Value.X = value;
    }

    public int Y {
        get => _position.Value.Y;
        set => _position.Value.Y = value;
    }

    #region Generated Boilerplate
    

    internal GridPositionBeanTilePositionImplemented(BeanContext ctx) : base(ctx) { }

    protected internal override void Bind(ref Chunk chunk) {
        _position = new Ref<TilePosition>(chunk.GetArray<TilePosition>(), Context);
    }


    protected internal override void Wire(BeanGraph graph) {
        // No [Autowired] fields on this impl.
    }

    public static BeanImplMetadata Metadata => new() {
        Type = typeof(GridPositionBeanTilePositionImplemented),
        Factory = ctx => new GridPositionBeanTilePositionImplemented(ctx),
        Require = [TypeId.FromComponent<TilePosition>()],
        Except = [],
        Priority = 0,
        ImplementedInterfaces = [TypeId.FromBean<IGridPositionBean>()],
        Dependencies = [],
        ComponentDependencies = [
            new BeanComponentDependency {
                Key = nameof(_position),
                ComponentType = TypeId.FromComponent<TilePosition>()
            }
        ]
    };

    [ModuleInitializer]
    internal static void InitializeArchBeanMetadata() {
        BeanRegistry.RegisterBeanImpl(Metadata);
    }

    #endregion
}

[Bean]
[Require(typeof(EntityPosition))]
internal sealed class GridPositionBeanEntityPositionImplemented : BeanBase, IGridPositionBean {
    [Component] private Ref<EntityPosition> _position;

    public int X {
        get => (int)_position.Value.X;
        set => _position.Value.X = value;
    }

    public int Y {
        get => (int)_position.Value.Y;
        set => _position.Value.Y = value;
    }

    #region Generated Boilerplate

    internal GridPositionBeanEntityPositionImplemented(BeanContext ctx) : base(ctx) { }

    protected internal override void Bind(ref Chunk chunk) {
        _position = new Ref<EntityPosition>(chunk.GetArray<EntityPosition>(), Context);
    }


    protected internal override void Wire(BeanGraph graph) {
        // No [Autowired] fields on this impl.
    }

    public static BeanImplMetadata Metadata => new() {
        Type = typeof(GridPositionBeanEntityPositionImplemented),
        Factory = ctx => new GridPositionBeanEntityPositionImplemented(ctx),
        Require = [TypeId.FromComponent<EntityPosition>()],
        Except = [],
        Priority = 0,
        ImplementedInterfaces = [TypeId.FromBean<IGridPositionBean>()],
        Dependencies = [],
        ComponentDependencies = [
            new BeanComponentDependency {
                Key = nameof(_position),
                ComponentType = TypeId.FromComponent<EntityPosition>()
            }
        ]
    };

    [ModuleInitializer]
    internal static void InitializeArchBeanMetadata() {
        BeanRegistry.RegisterBeanImpl(Metadata);
    }

    #endregion
}

internal interface IPositionPrinterBean : IBean {
    void Print();
}

[Bean]
internal sealed class PositionPrinterBean : BeanBase, IPositionPrinterBean {
    [Autowired] private IGridPositionBean _position;

    public void Print() {
        Console.WriteLine($"Entity {Context.Entity}, X = {_position!.X}, Y = {_position.Y}");
    }

    #region Generated Boilerplate

#pragma warning disable CS8618 // 在退出构造函数时，不可为 null 的字段必须包含非 null 值。请考虑添加 'required' 修饰符或声明为可以为 null。
    internal PositionPrinterBean(BeanContext ctx) : base(ctx) { }
#pragma warning restore CS8618 // 在退出构造函数时，不可为 null 的字段必须包含非 null 值。请考虑添加 'required' 修饰符或声明为可以为 null。

    protected internal override void Bind(ref Chunk chunk) {
        // No [Component] fields on this impl.
    }


    protected internal override void Wire(BeanGraph graph) {
        var id = BeanRegistry<IGridPositionBean>.Id;
        _position = (IGridPositionBean)graph.GetBean(id);
    }

    public static BeanImplMetadata Metadata => new() {
        Type = typeof(PositionPrinterBean),
        Factory = ctx => new PositionPrinterBean(ctx),
        Require = [],
        Except = [],
        Priority = 0,
        ImplementedInterfaces = [TypeId.FromBean<IPositionPrinterBean>()],
        Dependencies = [
            new BeanDependency {
                Key = nameof(_position),
                InterfaceType = TypeId.FromBean<IGridPositionBean>(),
                Cardinality = BeanDependency.CardinalityEnum.One
            }
        ],
        ComponentDependencies = []
    };

    [ModuleInitializer]
    internal static void InitializeArchBeanMetadata() {
        BeanRegistry.RegisterBeanImpl(Metadata);
    }

    #endregion
}

internal class Example {
    public static void Main() {
        var world = World.Create();
        var beans = new Beans(world, new Dictionary<Type, object>());
        world.Create(new TilePosition { X = 1, Y = 1 });
        world.Create(new TilePosition { X = 2, Y = 1 });
        world.Create(new EntityPosition { X = 3.1, Y = 1.2 });
        var ent = world.Create(new EntityPosition { X = 7.2, Y = 1.2 });

        using (var cur = beans.Peek(ent)) {
            cur.GetBean<IPositionPrinterBean>().Print();
            var pos = cur.GetBean<IGridPositionBean>();
            pos.X += 2;
        }

        beans.ForEach<IPositionPrinterBean>(bean => { bean.Print(); });
    }
}