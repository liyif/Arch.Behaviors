using System.Text;
using Arch.Bean.SourceGenerators.Arch.Bean.Generator;
using Xunit;

namespace Arch.Bean.SourceGenerators.Tests;

/// <summary>
/// Unit tests for <see cref="WireEmitter"/>. The emitter dispatches the assignment emitted for
/// each [Autowired] field by its <see cref="Cardinality"/> (One / Optional / Many), folding in
/// the IsArray flag so the Many-cardinality case can project through Enumerable.ToArray.
/// </summary>
public class WireEmitterTests {
    private static BeanModel NewModel(params AutowiredField[] autowired) =>
        new() {
            Namespace = "Demo",
            ClassName = "Demo",
            Accessibility = "internal",
            HintName = "Demo",
            ImplementedInterfaces = new[] { "global::IDemoBean" }.ToEquatableArray(),
            Components = EquatableArray<ComponentField>.Empty,
            Autowired = autowired.ToEquatableArray(),
            RequireComponents = EquatableArray<string>.Empty,
            ExceptComponents = EquatableArray<string>.Empty,
            Priority = 0,
        };

    private static string Emit(AutowiredField dep) {
        var sb = new StringBuilder();
        var model = NewModel(dep);
        WireEmitter.Append(sb, model, indent: 1);
        return sb.ToString();
    }

    [Fact]
    public void No_autowired_fields_emit_only_comment() {
        var sb = new StringBuilder();
        var model = NewModel();
        WireEmitter.Append(sb, model, indent: 1);

        var text = sb.ToString();
        Assert.Contains("// No [Autowired] fields on this impl.", text);
        Assert.Contains("protected internal override void Wire(global::Arch.Bean.BeanGraph graph) {", text);
    }

    [Fact]
    public void One_cardinality_emits_GetBean() {
        var text = Emit(new AutowiredField("_dep", "global::IDemoBean", Cardinality.One, false));
        Assert.Contains("_dep = graph.GetBean<global::IDemoBean>();", text);
        Assert.DoesNotContain("TryGetBean", text);
        Assert.DoesNotContain("GetBeanList", text);
    }

    [Fact]
    public void Optional_cardinality_emits_TryGetBean() {
        var text = Emit(new AutowiredField("_dep", "global::IDemoBean", Cardinality.Optional, false));
        Assert.Contains("_dep = graph.TryGetBean<global::IDemoBean>();", text);
    }

    [Fact]
    public void Many_cardinality_non_array_emits_GetBeanList() {
        var text = Emit(new AutowiredField("_deps", "global::IDemoBean", Cardinality.Many, false));
        Assert.Contains("_deps = graph.GetBeanList<global::IDemoBean>();", text);
        Assert.DoesNotContain("Enumerable.ToArray", text);
    }

    [Fact]
    public void Many_cardinality_array_wraps_with_ToArray() {
        var text = Emit(new AutowiredField("_deps", "global::IDemoBean", Cardinality.Many, true));
        Assert.Contains("_deps = global::System.Linq.Enumerable.ToArray(graph.GetBeanList<global::IDemoBean>());", text);
    }

    [Fact]
    public void Multiple_autowired_fields_emit_one_line_each() {
        var sb = new StringBuilder();
        var model = NewModel(
            new AutowiredField("_a", "global::IDemoBean", Cardinality.One, false),
            new AutowiredField("_b", "global::IOtherBean", Cardinality.Optional, false),
            new AutowiredField("_c", "global::IDemoBean", Cardinality.Many, false));
        WireEmitter.Append(sb, model, indent: 1);
        var text = sb.ToString();
        Assert.Contains("_a = graph.GetBean<global::IDemoBean>();", text);
        Assert.Contains("_b = graph.TryGetBean<global::IOtherBean>();", text);
        Assert.Contains("_c = graph.GetBeanList<global::IDemoBean>();", text);
    }
}