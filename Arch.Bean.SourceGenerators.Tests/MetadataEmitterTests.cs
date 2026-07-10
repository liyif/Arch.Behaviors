using System.Text;
using Arch.Bean.SourceGenerators.Arch.Bean.Generator;
using Xunit;

namespace Arch.Bean.SourceGenerators.Tests;

/// <summary>
/// Unit tests for <see cref="MetadataEmitter"/>. The emitter is a pure function over the
/// <see cref="BeanModel"/>: each <c>[Component]</c> becomes a <see cref="BeanComponentDependency"/>
/// and each <c>[Autowired]</c> becomes a <see cref="BeanDependency"/> with the right
/// <see cref="BeanDependency.CardinalityEnum"/>. Collections collapse to <c>[]</c> when empty.
/// </summary>
public class MetadataEmitterTests {
    private static BeanModel NewModel(
        EquatableArray<string>? require = null,
        EquatableArray<string>? except = null,
        int priority = 0,
        EquatableArray<string>? interfaces = null,
        EquatableArray<AutowiredField>? autowired = null,
        EquatableArray<ComponentField>? components = null,
        string ns = "Demo") =>
        new() {
            Namespace = ns,
            ClassName = "Demo",
            Accessibility = "internal",
            HintName = "Demo",
            ImplementedInterfaces = interfaces ?? new[] { "global::IDemoBean" }.ToEquatableArray(),
            Components = components ?? EquatableArray<ComponentField>.Empty,
            Autowired = autowired ?? EquatableArray<AutowiredField>.Empty,
            RequireComponents = require ?? EquatableArray<string>.Empty,
            ExceptComponents = except ?? EquatableArray<string>.Empty,
            Priority = priority,
        };

    private static string Emit(BeanModel model) {
        var sb = new StringBuilder();
        MetadataEmitter.Append(sb, model, indent: 1);
        return sb.ToString();
    }

    [Fact]
    public void Empty_model_emits_collapsed_collection_initializers() {
        var text = Emit(NewModel());

        Assert.Contains("public static global::Arch.Bean.BeanImplMetadata Metadata => new() {", text);
        Assert.Contains("Type = typeof(global::Demo.Demo),", text);
        Assert.Contains("Factory = ctx => new global::Demo.Demo(ctx),", text);
        Assert.Contains("Require = [],", text);
        Assert.Contains("Except = [],", text);
        Assert.Contains("ImplementedInterfaces = [", text);
        Assert.Contains("global::Arch.Bean.TypeId.FromBean<global::IDemoBean>()", text);
        Assert.Contains("Dependencies = [],", text);
        Assert.Contains("ComponentDependencies = []", text);
        Assert.Contains("};", text);
    }

    [Fact]
    public void Require_components_emit_FromComponent_typeids() {
        var text = Emit(NewModel(require: new[] { "global::A" }.ToEquatableArray()));
        Assert.Contains("Require = [", text);
        Assert.Contains("global::Arch.Bean.TypeId.FromComponent<global::A>()", text);
    }

    [Fact]
    public void Except_components_emit_FromComponent_typeids() {
        var text = Emit(NewModel(except: new[] { "global::B", "global::C" }.ToEquatableArray()));
        Assert.Contains("global::Arch.Bean.TypeId.FromComponent<global::B>(),", text);
        Assert.Contains("global::Arch.Bean.TypeId.FromComponent<global::C>()", text);
        Assert.DoesNotContain("global::Arch.Bean.TypeId.FromComponent<global::C>(),", text);
    }

    [Fact]
    public void Priority_value_is_emitted_verbatim() {
        var text = Emit(NewModel(priority: 42));
        Assert.Contains("Priority = 42,", text);
    }

    [Fact]
    public void Global_namespace_class_emits_global_class_name() {
        var text = Emit(NewModel(ns: ""));
        Assert.Contains("Type = typeof(global::Demo),", text);
        Assert.Contains("Factory = ctx => new global::Demo(ctx),", text);
    }

    [Fact]
    public void Each_component_field_emits_a_componentdependency_entry() {
        var text = Emit(NewModel(components: new[] {
            new ComponentField("_pos", "global::Demo.Position"),
            new ComponentField("_vel", "global::Demo.Velocity"),
        }.ToEquatableArray()));

        Assert.Contains("ComponentDependencies = [", text);
        Assert.Contains("Key = nameof(_pos),", text);
        Assert.Contains("ComponentType = global::Arch.Bean.TypeId.FromComponent<global::Demo.Position>()", text);
        Assert.Contains("Key = nameof(_vel),", text);
        Assert.Contains("ComponentType = global::Arch.Bean.TypeId.FromComponent<global::Demo.Velocity>()", text);
    }

    [Fact]
    public void Each_autowired_field_emits_a_dependency_with_matching_cardinality() {
        var text = Emit(NewModel(autowired: new[] {
            new AutowiredField("_dep", "global::IDemoBean", Cardinality.One, false),
            new AutowiredField("_opt", "global::IDemoBean", Cardinality.Optional, false),
            new AutowiredField("_many", "global::IDemoBean", Cardinality.Many, false),
        }.ToEquatableArray()));

        Assert.Contains("Dependencies = [", text);
        Assert.Contains("Key = nameof(_dep),", text);
        Assert.Contains("InterfaceType = global::Arch.Bean.TypeId.FromBean<global::IDemoBean>(),", text);
        Assert.Contains("Cardinality = global::Arch.Bean.BeanDependency.CardinalityEnum.One", text);
        Assert.Contains("Cardinality = global::Arch.Bean.BeanDependency.CardinalityEnum.Optional", text);
        Assert.Contains("Cardinality = global::Arch.Bean.BeanDependency.CardinalityEnum.Many", text);
    }

    [Fact]
    public void Component_init_list_last_entry_has_no_trailing_comma() {
        var text = Emit(NewModel(autowired: null, components:
            new[] { new ComponentField("_p", "global::Demo.Position") }.ToEquatableArray()));
        // The closing ] of ComponentDependencies immediately follows the last entry, no trailing comma
        Assert.Contains(
            "                ComponentType = global::Arch.Bean.TypeId.FromComponent<global::Demo.Position>()\n" +
            "            }", text);
    }

    [Fact]
    public void Bean_interfaces_emit_FromBean_typeids() {
        var text = Emit(NewModel(interfaces: new[] {
            "global::IDemoBean", "global::IOtherBean" }.ToEquatableArray()));
        Assert.Contains("TypeId.FromBean<global::IDemoBean>(),", text);
        Assert.Contains("TypeId.FromBean<global::IOtherBean>()", text);
    }
}