#region

using Arch.Core;

#endregion

namespace Arch.Bean;

public sealed record BeanImplMetadata {
    public required IReadOnlyList<BeanComponentDependency> ComponentDependencies;
    public required IReadOnlyList<BeanDependency> Dependencies;
    public required IReadOnlyList<TypeId> Except;
    public required Func<BeanContext, BeanBase> Factory;

    public required IReadOnlyList<TypeId> ImplementedInterfaces;
    public required int Priority;
    public required IReadOnlyList<TypeId> Require;
    public required Type Type;
}

public sealed record TypeId {
    public required int Id;
    public required Type Type;

    public static TypeId FromBean<T>() where T : IBean {
        return new TypeId { Type = typeof(T), Id = BeanRegistry<T>.Id };
    }

    public static TypeId FromComponent<T>() {
        return new TypeId { Type = typeof(T), Id = Component<T>.ComponentType.Id };
    }
}

public sealed record BeanDependency {
    public enum CardinalityEnum {
        One,
        Optional,
        Many
    }

    public required CardinalityEnum Cardinality;
    public required TypeId InterfaceType;

    public required string Key;
}

public sealed record BeanComponentDependency {
    public required TypeId ComponentType;
    public required string Key;
}