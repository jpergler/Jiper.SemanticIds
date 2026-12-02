namespace Jiper.SemanticIds;

/// <summary>
/// Marks a <c>partial record</c> as a semantic ID. The source generator then derives it from
/// <see cref="SemanticId{TSelf}"/> and adds the JSON and type converters, so the type needs no body:
/// <code>[SemanticId("orders")] public sealed partial record OrderId;</code>
/// </summary>
/// <param name="prefix">The prefix of the ID, such as <c>orders</c>.</param>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class SemanticIdAttribute(string prefix) : Attribute
{
    /// <summary>The prefix of the ID, such as <c>orders</c>.</summary>
    public string Prefix { get; } = prefix;

    /// <summary>The character between the prefix and the local part. <c>/</c> by default.</summary>
    public char Separator { get; init; } = SemanticIdFormat.DefaultSeparator;
}
