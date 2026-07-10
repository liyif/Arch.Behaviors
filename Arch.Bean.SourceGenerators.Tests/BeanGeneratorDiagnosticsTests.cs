using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace Arch.Bean.SourceGenerators.Tests;

/// <summary>
/// Integration tests through <see cref="BeanGenerator"/>. The generator's emission side is
/// currently commented out, so these tests assert on the diagnostics surfaced by
/// <see cref="ModelExtractor"/> over a variety of [Bean]-annotated authoring shapes.
/// </summary>
public class BeanGeneratorDiagnosticsTests {
    private const string BeanFragmentBase = """
        using System.Collections.Generic;
        using Arch.Bean;
        using Arch.Bean.Attributes;
        using Arch.Core;

        public interface IDemoBean : IBean { }
        public interface IOtherBean : IBean { }

        public struct Position { public int X, Y; }
        public struct Velocity { public int Vx, Vy; }

        """;

    /** Helper for assembling compilations with the standard prelude plus user classes. */
    private static string Program(string body) => BeanFragmentBase + body;

    [Fact]
    public async Task Valid_bean_impl_produces_no_generator_diagnostics() {
        const string source = """
            [Bean]
            [Require(typeof(Position))]
            internal sealed partial class ValidDemo : BeanBase, IDemoBean {
                [Component] private Ref<Position> _position;
            }
            """;
        var result = await GeneratorTestKit.RunAsync(Program(source));
        var genDiags = result.GeneratorDiagnostics.Where(d => d.Id.StartsWith("ARCHBEAN")).ToArray();
        Assert.Empty(genDiags);
    }

    [Fact]
    public async Task Non_partial_bean_emits_archbean001() {
        const string source = """
            [Bean]
            internal sealed class NonPartialDemo : BeanBase, IDemoBean {
            }
            """;
        var result = await GeneratorTestKit.RunAsync(Program(source));
        Assert.Contains("ARCHBEAN001", result.GeneratorDiagnosticIds);
    }

    [Fact]
    public async Task Non_bean_base_emits_archbean002() {
        const string source = """
            [Bean]
            internal sealed partial class NoBeanBaseDemo : IDemoBean { }
            """;
        var result = await GeneratorTestKit.RunAsync(Program(source));
        Assert.Contains("ARCHBEAN002", result.GeneratorDiagnosticIds);
    }

    [Fact]
    public async Task Abstract_bean_emits_archbean003() {
        const string source = """
            [Bean]
            internal abstract partial class AbstractDemo : BeanBase, IDemoBean {
            }
            """;
        var result = await GeneratorTestKit.RunAsync(Program(source));
        Assert.Contains("ARCHBEAN003", result.GeneratorDiagnosticIds);
    }

    [Fact]
    public async Task Static_bean_emits_archbean003() {
        const string source = """
            [Bean]
            internal static partial class StaticDemo : BeanBase, IDemoBean {
            }
            """;
        var result = await GeneratorTestKit.RunAsync(Program(source));
        Assert.Contains("ARCHBEAN003", result.GeneratorDiagnosticIds);
    }

    [Fact]
    public async Task No_bean_interface_emits_archbean004() {
        const string source = """
            [Bean]
            internal sealed partial class NoInterfaceDemo : BeanBase {
            }
            """;
        var result = await GeneratorTestKit.RunAsync(Program(source));
        Assert.Contains("ARCHBEAN004", result.GeneratorDiagnosticIds);
    }

    [Fact]
    public async Task Component_field_not_ref_emits_archbean005() {
        const string source = """
            [Bean]
            internal sealed partial class ComponentFieldDemo : BeanBase, IDemoBean {
                [Component] private Position _position;
            }
            """;
        var result = await GeneratorTestKit.RunAsync(Program(source));
        Assert.Contains("ARCHBEAN005", result.GeneratorDiagnosticIds);
    }

    [Fact]
    public async Task Autowired_field_not_bean_interface_emits_archbean006() {
        const string source = """
            [Bean]
            internal sealed partial class BadAutowiredDemo : BeanBase, IDemoBean {
                [Autowired] private int _number;
            }
            """;
        var result = await GeneratorTestKit.RunAsync(Program(source));
        Assert.Contains("ARCHBEAN006", result.GeneratorDiagnosticIds);
    }

    [Fact]
    public async Task Require_on_bean_interface_emits_archbean007() {
        const string source = """
            [Bean]
            [Require(typeof(IDemoBean))]
            internal sealed partial class RequireBeanInterfaceDemo : BeanBase, IDemoBean {
            }
            """;
        var result = await GeneratorTestKit.RunAsync(Program(source));
        Assert.Contains("ARCHBEAN007", result.GeneratorDiagnosticIds);
    }

    [Fact]
    public async Task Except_on_bean_interface_emits_archbean007() {
        const string source = """
            [Bean]
            [Except(typeof(IOtherBean))]
            internal sealed partial class ExceptBeanInterfaceDemo : BeanBase, IDemoBean {
            }
            """;
        var result = await GeneratorTestKit.RunAsync(Program(source));
        Assert.Contains("ARCHBEAN007", result.GeneratorDiagnosticIds);
    }

    [Fact]
    public async Task Diagnostic_message_for_non_partial_includes_class_name() {
        const string source = """
            [Bean]
            internal sealed class NamedDemoClass : BeanBase, IDemoBean { }
            """;
        var result = await GeneratorTestKit.RunAsync(Program(source));
        var notPartial = result.GeneratorDiagnosticMessages
            .FirstOrDefault(x => x.Id == "ARCHBEAN001");
        Assert.True(notPartial.Message.Contains("NamedDemoClass"),
            "ARCHBEAN001 message should contain the class name; got: " + notPartial.Message);
    }

    [Fact]
    public async Task Diagnostic_message_for_component_field_includes_field_name() {
        const string source = """
            [Bean]
            internal sealed partial class FieldMsgDemo : BeanBase, IDemoBean {
                [Component] private Position _positionTooTight;
            }
            """;
        var result = await GeneratorTestKit.RunAsync(Program(source));
        var compNotRef = result.GeneratorDiagnosticMessages
            .FirstOrDefault(x => x.Id == "ARCHBEAN005");
        Assert.True(compNotRef.Message.Contains("_positionTooTight"),
            "ARCHBEAN005 message should contain the field name; got: " + compNotRef.Message);
    }

    [Fact]
    public async Task Autowired_optional_bean_interface_does_not_produce_diagnostics() {
        const string source = """
            [Bean]
            internal sealed partial class OptionalAutowiredDemo : BeanBase, IDemoBean {
                [Autowired] private IDemoBean? _other;
            }
            """;
        var result = await GeneratorTestKit.RunAsync(Program(source));
        Assert.DoesNotContain("ARCHBEAN006", result.GeneratorDiagnosticIds);
        Assert.DoesNotContain("ARCHBEAN005", result.GeneratorDiagnosticIds);
    }

    [Fact]
    public async Task Autowired_collection_of_bean_interface_does_not_produce_diagnostics() {
        const string source = """
            [Bean]
            internal sealed partial class ManyAutowiredDemo : BeanBase, IDemoBean {
                [Autowired] private IReadOnlyList<IDemoBean> _others;
            }
            """;
        var result = await GeneratorTestKit.RunAsync(Program(source));
        Assert.DoesNotContain("ARCHBEAN006", result.GeneratorDiagnosticIds);
    }

    [Fact]
    public async Task Autowired_array_of_bean_interface_does_not_produce_diagnostics() {
        const string source = """
            [Bean]
            internal sealed partial class ArrayAutowiredDemo : BeanBase, IDemoBean {
                [Autowired] private IDemoBean[] _others;
            }
            """;
        var result = await GeneratorTestKit.RunAsync(Program(source));
        Assert.DoesNotContain("ARCHBEAN006", result.GeneratorDiagnosticIds);
    }

    [Fact]
    public async Task Autowired_enumerable_of_bean_interface_does_not_produce_diagnostics() {
        const string source = """
            [Bean]
            internal sealed partial class EnumAutowiredDemo : BeanBase, IDemoBean {
                [Autowired] private IEnumerable<IDemoBean> _others;
            }
            """;
        var result = await GeneratorTestKit.RunAsync(Program(source));
        Assert.DoesNotContain("ARCHBEAN006", result.GeneratorDiagnosticIds);
    }

    [Fact]
    public async Task Priority_attribute_does_not_alter_diagnostics() {
        const string source = """
            [Bean]
            [Priority(42)]
            internal sealed partial class PriorityDemo : BeanBase, IDemoBean {
            }
            """;
        var result = await GeneratorTestKit.RunAsync(Program(source));
        Assert.Empty(result.GeneratorDiagnostics.Where(d => d.Id.StartsWith("ARCHBEAN")));
    }

    [Fact]
    public async Task Multiple_bean_classes_share_diagnostics() {
        const string source = """
            [Bean]
            internal sealed class Bad1 : BeanBase, IDemoBean { }
            [Bean]
            internal sealed partial class Good1 : BeanBase, IDemoBean { }
            [Bean]
            internal sealed class Bad2 : BeanBase, IDemoBean { }
            """;
        var result = await GeneratorTestKit.RunAsync(Program(source));
        var ids = result.GeneratorDiagnosticIds.ToList();
        Assert.Equal(2, ids.Count(id => id == "ARCHBEAN001"));
    }

    [Fact]
    public async Task Generator_runs_without_exception_on_many_classes() {
        const string source = """
            [Require(typeof(Position))]
            [Bean]
            internal sealed partial class A1 : BeanBase, IDemoBean { [Component] private Ref<Position> _pos; }
            [Bean]
            internal sealed partial class A2 : BeanBase, IDemoBean { [Autowired] private A1? _a; }
            [Bean]
            [Require(typeof(Velocity))]
            [Except(typeof(Position))]
            internal sealed partial class A3 : BeanBase, IOtherBean { }
            [Bean]
            [Priority(7)]
            internal sealed partial class A4 : BeanBase, IDemoBean { [Component] private Ref<Position> _p; }
            [Bean]
            internal static partial class BadStaticClass : BeanBase, IDemoBean { }
            """;
        var result = await GeneratorTestKit.RunAsync(Program(source));
        Assert.NotEmpty(result.GeneratorDiagnostics);
    }
}