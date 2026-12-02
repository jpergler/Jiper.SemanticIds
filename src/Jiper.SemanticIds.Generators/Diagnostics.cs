using Microsoft.CodeAnalysis;

namespace Jiper.SemanticIds.Generators;

internal static class Diagnostics
{
    private const string Category = "SemanticIds";

    public static readonly DiagnosticDescriptor NotPartialRecordClass = new(
        "JSID001",
        "Semantic ID must be a partial record class",
        "'{0}' is marked with [SemanticId] but is not a partial record class; declare it as 'public sealed partial record {0};'",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor InvalidFormat = new(
        "JSID002",
        "Semantic ID prefix or separator is not valid",
        "[SemanticId] on '{0}': {1}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor Nested = new(
        "JSID003",
        "Semantic ID cannot be a nested type",
        "'{0}' is nested in another type; declare semantic IDs at namespace level",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor DuplicatePrefix = new(
        "JSID004",
        "Two semantic ID types use the same prefix",
        "'{0}' uses the prefix '{1}', which '{2}' uses too; their values would look the same",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);
}
