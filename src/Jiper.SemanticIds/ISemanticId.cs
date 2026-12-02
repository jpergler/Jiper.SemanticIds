namespace Jiper.SemanticIds;

/// <summary>
/// A semantic ID: a string made of a fixed prefix, a separator and a local part, such as <c>orders/123</c>.
/// Every type derived from <see cref="SemanticId{TSelf}"/> implements it, so integrations can handle all IDs at once.
/// </summary>
public interface ISemanticId
{
    /// <summary>The full ID, such as <c>orders/123</c>. This is what gets stored and serialized.</summary>
    string Value { get; }

    /// <summary>The prefix of the ID type, such as <c>orders</c>.</summary>
    string Prefix { get; }

    /// <summary>The part after the prefix and the separator, such as <c>123</c>. Handy in URLs.</summary>
    string LocalId { get; }
}
