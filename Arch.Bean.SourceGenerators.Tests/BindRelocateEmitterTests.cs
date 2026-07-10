using System.Text;
using Arch.Bean.SourceGenerators.Arch.Bean.Generator;
using Xunit;

namespace Arch.Bean.SourceGenerators.Tests;

/// <summary>
/// Unit tests for <see cref="BindRelocateEmitter"/>. Each test constructs a <see cref="BeanModel"/>
/// and asserts on the emitted Bind/Relocate text directly. The emitter is a pure function over
/// the <see cref="EquatableArray{ComponentField}"/> list, so these tests need no Roslyn.
/// </summary>
public class BindRelocateEmitterTests {
    private static BeanModel NewModel(params ComponentField[] components) =>
        new() {
            Namespace = "Demo",
            ClassName = "Demo",
            Accessibility = "internal",
            HintName = "Demo",
            ImplementedInterfaces = new[] { "global::IDemoBean" }.ToEquatableArray(),
            Components = components.ToEquatableArray(),
            Autowired = EquatableArray<AutowiredField>.Empty,
            RequireComponents = EquatableArray<string>.Empty,
            ExceptComponents = EquatableArray<string>.Empty,
            Priority = 0,
        };

    [Fact]
    public void Append_no_components_emits_empty_body_comments() {
        var sb = new StringBuilder();
        var model = NewModel();
        BindRelocateEmitter.Append(sb, model, indent: 1);

        var text = sb.ToString();
        Assert.Contains("protected internal override void Bind(ref global::Arch.Core.Chunk chunk) {", text);
        Assert.Contains("protected internal override void Relocate(int slot) {", text);
        Assert.Contains("// No [Component] fields on this impl.", text);
        Assert.DoesNotContain("new global::Arch.Bean.Ref<", text);
        Assert.DoesNotContain(".Relocate(slot);", text);
    }

    [Fact]
    public void Append_single_component_emits_bind_and_relocate_for_field() {
        var sb = new StringBuilder();
        var model = NewModel(new ComponentField("_position", "global::Demo.Position"));
        BindRelocateEmitter.Append(sb, model, indent: 1);

        var text = sb.ToString();

        // Bind: _position = new Ref<global::Demo.Position>(chunk.GetArray<global::Demo.Position>(), 0);
        Assert.Contains("_position = new global::Arch.Bean.Ref<global::Demo.Position>" +
                        "(chunk.GetArray<global::Demo.Position>(), 0);", text);

        // Relocate: _position.Relocate(slot);
        Assert.Contains("_position.Relocate(slot);", text);
    }

    [Fact]
    public void Append_multiple_components_emit_one_line_per_field() {
        var sb = new StringBuilder();
        var model = NewModel(
            new ComponentField("_pos", "global::Demo.Position"),
            new ComponentField("_vel", "global::Demo.Velocity"));
        BindRelocateEmitter.Append(sb, model, indent: 0);

        var text = sb.ToString();
        Assert.Contains("_pos = new global::Arch.Bean.Ref<global::Demo.Position>(chunk.GetArray<global::Demo.Position>(), 0);", text);
        Assert.Contains("_vel = new global::Arch.Bean.Ref<global::Demo.Velocity>(chunk.GetArray<global::Demo.Velocity>(), 0);", text);
        Assert.Contains("_pos.Relocate(slot);", text);
        Assert.Contains("_vel.Relocate(slot);", text);
    }

    [Fact]
    public void Append_indents_deeper_when_indent_is_two() {
        var sb = new StringBuilder();
        var model = NewModel(new ComponentField("_x", "global::Demo.Position"));
        BindRelocateEmitter.Append(sb, model, indent: 2);
        var text = sb.ToString();
        Assert.Contains("        protected internal override void Bind(ref global::Arch.Core.Chunk chunk) {", text);
        Assert.Contains("            _x = new global::Arch.Bean.Ref<global::Demo.Position>" +
                        "(chunk.GetArray<global::Demo.Position>(), 0);", text);
    }
}