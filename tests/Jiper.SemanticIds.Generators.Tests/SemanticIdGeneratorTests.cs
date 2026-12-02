using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Jiper.SemanticIds.Generators.Tests;

public class SemanticIdGeneratorTests
{
    [Fact]
    public void A_partial_record_gets_its_other_half()
    {
        var (diagnostics, generated) = Run("""
            namespace Shop;

            [Jiper.SemanticIds.SemanticId("orders")]
            public sealed partial record OrderId;
            """);

        Assert.Empty(diagnostics);
        var source = Assert.Single(generated);
        Assert.Contains("partial record OrderId : global::Jiper.SemanticIds.SemanticId<OrderId>", source, StringComparison.Ordinal);
        Assert.Contains("public static string Prefix => \"orders\";", source, StringComparison.Ordinal);
        Assert.Contains("SemanticIdJsonConverter<OrderId>", source, StringComparison.Ordinal);
        Assert.Contains("SemanticIdTypeConverter<OrderId>", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Separator", source, StringComparison.Ordinal);
    }

    [Fact]
    public void A_custom_separator_is_generated()
    {
        var (diagnostics, generated) = Run("""
            [Jiper.SemanticIds.SemanticId("tickets", Separator = ':')]
            public sealed partial record TicketId;
            """);

        Assert.Empty(diagnostics);
        Assert.Contains("Separator => ':'", Assert.Single(generated), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("public sealed record OrderId;")]
    [InlineData("public sealed partial class OrderId;")]
    [InlineData("public readonly partial record struct OrderId;")]
    public void A_type_that_is_not_a_partial_record_class_is_an_error(string declaration) =>
        AssertOnlyDiagnostic("JSID001", $"[Jiper.SemanticIds.SemanticId(\"orders\")] {declaration}");

    [Theory]
    [InlineData("\"\"")]
    [InlineData("\"or/ders\"")]
    [InlineData("\"or ders\"")]
    [InlineData("\"orders\", Separator = 'x'")]
    public void An_invalid_prefix_or_separator_is_an_error(string arguments) =>
        AssertOnlyDiagnostic("JSID002", $"[Jiper.SemanticIds.SemanticId({arguments})] public sealed partial record OrderId;");

    [Fact]
    public void A_nested_type_is_an_error() =>
        AssertOnlyDiagnostic("JSID003", """
            public static partial class Ids
            {
                [Jiper.SemanticIds.SemanticId("orders")] public sealed partial record OrderId;
            }
            """);

    [Fact]
    public void Two_types_with_the_same_prefix_are_a_warning()
    {
        var (diagnostics, generated) = Run("""
            [Jiper.SemanticIds.SemanticId("orders")] public sealed partial record OrderId;
            [Jiper.SemanticIds.SemanticId("orders")] public sealed partial record OtherOrderId;
            """);

        Assert.Equal("JSID004", Assert.Single(diagnostics).Id);
        Assert.Equal(2, generated.Length);
    }

    private static void AssertOnlyDiagnostic(string id, string source)
    {
        var (diagnostics, generated) = Run(source);

        Assert.Equal(id, Assert.Single(diagnostics, d => d.Id.StartsWith("JSID", StringComparison.Ordinal)).Id);
        Assert.Empty(generated);
    }

    private static (ImmutableArray<Diagnostic> Diagnostics, ImmutableArray<string> Generated) Run(string source)
    {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path))
            .Append(MetadataReference.CreateFromFile(typeof(SemanticIdAttribute).Assembly.Location));
        var compilation = CSharpCompilation.Create(
            "Test",
            [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Latest))],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        var driver = CSharpGeneratorDriver.Create(new SemanticIdGenerator())
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out var generatorDiagnostics, TestContext.Current.CancellationToken);
        var result = driver.GetRunResult();

        // when the generator emitted code, the whole program must compile without warnings
        var compileDiagnostics = result.GeneratedTrees.IsEmpty
            ? []
            : output.GetDiagnostics(TestContext.Current.CancellationToken).Where(d => d.Severity >= DiagnosticSeverity.Warning);
        return (
            generatorDiagnostics.AddRange(compileDiagnostics),
            [.. result.GeneratedTrees.Select(tree => tree.ToString())]);
    }
}
