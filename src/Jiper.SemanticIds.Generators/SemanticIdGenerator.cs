using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Jiper.SemanticIds.Generators;

/// <summary>
/// For every <c>[SemanticId("prefix")] partial record</c> it writes the other half of the type: the base type,
/// the prefix, the factory and the JSON and type converter attributes.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class SemanticIdGenerator : IIncrementalGenerator
{
    private const string AttributeName = "Jiper.SemanticIds.SemanticIdAttribute";
    private const char DefaultSeparator = '/';

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var ids = context.SyntaxProvider.ForAttributeWithMetadataName(
            AttributeName,
            static (node, _) => node is TypeDeclarationSyntax,
            static (ctx, _) => Describe(ctx));

        context.RegisterSourceOutput(ids, static (spc, id) =>
        {
            foreach (var diagnostic in id.Diagnostics)
            {
                spc.ReportDiagnostic(diagnostic.ToDiagnostic());
            }

            if (id.Diagnostics.Count == 0)
            {
                spc.AddSource($"{id.FullName}.SemanticId.g.cs", SourceText.From(Render(id), Encoding.UTF8));
            }
        });

        context.RegisterSourceOutput(ids.Collect(), static (spc, all) => ReportDuplicatePrefixes(spc, all));
    }

    private static IdModel Describe(GeneratorAttributeSyntaxContext ctx)
    {
        var symbol = (INamedTypeSymbol)ctx.TargetSymbol;
        var syntax = (TypeDeclarationSyntax)ctx.TargetNode;
        var location = LocationInfo.From(syntax.Identifier.GetLocation());
        var diagnostics = new List<DiagnosticInfo>();

        var attribute = ctx.Attributes[0];
        var prefix = attribute.ConstructorArguments.Length == 1 ? attribute.ConstructorArguments[0].Value as string : null;
        var separator = DefaultSeparator;
        foreach (var named in attribute.NamedArguments)
        {
            if (named.Key == "Separator" && named.Value.Value is char c)
            {
                separator = c;
            }
        }

        var isPartialRecordClass = syntax is RecordDeclarationSyntax record
            && !record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword)
            && syntax.Modifiers.Any(SyntaxKind.PartialKeyword);
        if (!isPartialRecordClass)
        {
            diagnostics.Add(new DiagnosticInfo(Diagnostics.NotPartialRecordClass, location, symbol.Name));
        }

        if (symbol.ContainingType is not null)
        {
            diagnostics.Add(new DiagnosticInfo(Diagnostics.Nested, location, symbol.Name));
        }

        if (symbol.TypeParameters.Length > 0)
        {
            diagnostics.Add(new DiagnosticInfo(Diagnostics.InvalidFormat, location, symbol.Name, "a semantic ID cannot be generic"));
        }

        var formatError = ValidateFormat(prefix, separator);
        if (formatError is not null)
        {
            diagnostics.Add(new DiagnosticInfo(Diagnostics.InvalidFormat, location, symbol.Name, formatError));
        }

        var ns = symbol.ContainingNamespace.IsGlobalNamespace ? null : symbol.ContainingNamespace.ToDisplayString();
        return new IdModel(
            ns,
            symbol.Name,
            symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Replace("global::", string.Empty),
            prefix ?? string.Empty,
            separator,
            location,
            new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutableArray()));
    }

    // the same rules as SemanticIdFormat.ValidatePrefix, so a bad prefix fails the build instead of the first use
    private static string? ValidateFormat(string? prefix, char separator)
    {
        if (char.IsWhiteSpace(separator) || char.IsControl(separator) || char.IsLetterOrDigit(separator))
        {
            return $"the separator '{separator}' must be a punctuation character such as '/'";
        }

        if (string.IsNullOrEmpty(prefix))
        {
            return "the prefix must not be empty";
        }

        if (prefix!.IndexOf(separator) >= 0)
        {
            return $"the prefix '{prefix}' must not contain the separator '{separator}'";
        }

        return prefix.Any(c => char.IsWhiteSpace(c) || char.IsControl(c)) ? $"the prefix '{prefix}' must not contain white space" : null;
    }

    private static void ReportDuplicatePrefixes(SourceProductionContext spc, ImmutableArray<IdModel> all)
    {
        foreach (var group in all.Where(id => id.Diagnostics.Count == 0).GroupBy(id => (id.Prefix, id.Separator)))
        {
            var first = group.First();
            foreach (var other in group.Skip(1))
            {
                spc.ReportDiagnostic(new DiagnosticInfo(Diagnostics.DuplicatePrefix, other.Location, other.Name, other.Prefix, first.Name).ToDiagnostic());
            }
        }
    }

    private static string Render(IdModel id)
    {
        var prefixLiteral = SymbolDisplay.FormatLiteral(id.Prefix, quote: true);
        var separatorMember = id.Separator == DefaultSeparator
            ? string.Empty
            : $"""

                /// <summary>The character between the prefix and the local part.</summary>
                static char global::Jiper.SemanticIds.ISemanticIdDefinition<{id.Name}>.Separator => {SymbolDisplay.FormatLiteral(id.Separator, quote: true)};

            """;

        var body = $$"""
            [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Jiper.SemanticIds.SemanticIdJsonConverter<{{id.Name}}>))]
            [global::System.ComponentModel.TypeConverter(typeof(global::Jiper.SemanticIds.SemanticIdTypeConverter<{{id.Name}}>))]
            partial record {{id.Name}} : global::Jiper.SemanticIds.SemanticId<{{id.Name}}>, global::Jiper.SemanticIds.ISemanticIdDefinition<{{id.Name}}>
            {
                /// <summary>The prefix of the ID: <c>{{System.Security.SecurityElement.Escape(id.Prefix)}}</c>.</summary>
                public static string Prefix => {{prefixLiteral}};
            {{separatorMember}}
                private {{id.Name}}(string localId)
                    : base(localId)
                {
                }

                static {{id.Name}} global::Jiper.SemanticIds.ISemanticIdDefinition<{{id.Name}}>.Create(string localId) => new(localId);
            }
            """;

        var builder = new StringBuilder();
        builder.AppendLine("// <auto-generated by Jiper.SemanticIds />");
        builder.AppendLine("#nullable enable");
        builder.AppendLine();
        if (id.Namespace is not null)
        {
            builder.AppendLine($"namespace {id.Namespace};");
            builder.AppendLine();
        }

        builder.AppendLine(body);
        return builder.ToString();
    }
}
