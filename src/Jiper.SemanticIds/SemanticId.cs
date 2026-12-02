using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace Jiper.SemanticIds;

/// <summary>
/// The base type of a semantic ID such as <c>orders/123</c>. An ID is immutable, compares by its value and its type,
/// and prints as its value. Prefer the source generator over deriving by hand:
/// <code>[SemanticId("orders")] public sealed partial record OrderId;</code>
/// </summary>
/// <typeparam name="TSelf">The ID type itself.</typeparam>
[TypeConverter(typeof(SemanticIdTypeConverter))]
public abstract record SemanticId<TSelf> : ISemanticId, IComparable<TSelf>, IComparable, IParsable<TSelf>
    where TSelf : SemanticId<TSelf>, ISemanticIdDefinition<TSelf>
{
    /// <summary>Creates the ID from its local part, such as <c>123</c>.</summary>
    /// <exception cref="ArgumentException">The local part is empty, contains the separator or white space.</exception>
    protected SemanticId(string localId)
    {
        ArgumentNullException.ThrowIfNull(localId);
        var error = SemanticIdFormat.ValidateLocalId(localId, TSelf.Separator);
        if (error is not null)
        {
            throw new ArgumentException(error, nameof(localId));
        }

        LocalId = localId;
        Value = string.Concat(TSelf.Prefix, TSelf.Separator.ToString(), localId);
    }

    /// <inheritdoc />
    public string Value { get; }

    /// <inheritdoc />
    public string LocalId { get; }

    string ISemanticId.Prefix => TSelf.Prefix;

    /// <summary>
    /// Parses a full ID such as <c>orders/123</c>, or only its local part such as <c>123</c>.
    /// Use <see cref="ParseExact"/> when only the full form is acceptable.
    /// </summary>
    /// <exception cref="FormatException">The value is not an ID of this type.</exception>
    public static TSelf Parse(string value) =>
        TryParseCore(value, allowLocalId: true, out var id, out var error) ? id : throw new FormatException(error);

    /// <summary>Parses only a full ID such as <c>orders/123</c>; a bare local part is refused.</summary>
    /// <exception cref="FormatException">The value is not a full ID of this type.</exception>
    public static TSelf ParseExact(string value) =>
        TryParseCore(value, allowLocalId: false, out var id, out var error) ? id : throw new FormatException(error);

    /// <summary>Tries to parse a full ID such as <c>orders/123</c>, or only its local part such as <c>123</c>.</summary>
    public static bool TryParse([NotNullWhen(true)] string? value, [MaybeNullWhen(false)] out TSelf id) =>
        TryParseCore(value, allowLocalId: true, out id, out _);

    /// <summary>Tries to parse only a full ID such as <c>orders/123</c>.</summary>
    public static bool TryParseExact([NotNullWhen(true)] string? value, [MaybeNullWhen(false)] out TSelf id) =>
        TryParseCore(value, allowLocalId: false, out id, out _);

    /// <summary>Creates the ID from its local part, such as <c>123</c>.</summary>
    /// <exception cref="ArgumentException">The local part is empty, contains the separator or white space.</exception>
    public static TSelf FromLocalId(string localId) => TSelf.Create(localId);

    /// <summary>Creates a new ID with a generated, time-ordered local part.</summary>
    public static TSelf New() => TSelf.Create(TSelf.NewLocalId());

    static TSelf IParsable<TSelf>.Parse(string s, IFormatProvider? provider) => Parse(s);

    static bool IParsable<TSelf>.TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [MaybeNullWhen(false)] out TSelf result) =>
        TryParse(s, out result);

    /// <summary>Compares by <see cref="Value"/>, ordinally.</summary>
    public int CompareTo(TSelf? other) => other is null ? 1 : string.CompareOrdinal(Value, other.Value);

    int IComparable.CompareTo(object? obj) => obj switch
    {
        null => 1,
        TSelf other => CompareTo(other),
        _ => throw new ArgumentException($"Object must be of type {typeof(TSelf).Name}.", nameof(obj)),
    };

    /// <summary>Whether <paramref name="left"/> sorts before <paramref name="right"/>; <see langword="null"/> sorts first.</summary>
    public static bool operator <(SemanticId<TSelf>? left, SemanticId<TSelf>? right) => Compare(left, right) < 0;

    /// <summary>Whether <paramref name="left"/> sorts before or equals <paramref name="right"/>.</summary>
    public static bool operator <=(SemanticId<TSelf>? left, SemanticId<TSelf>? right) => Compare(left, right) <= 0;

    /// <summary>Whether <paramref name="left"/> sorts after <paramref name="right"/>.</summary>
    public static bool operator >(SemanticId<TSelf>? left, SemanticId<TSelf>? right) => Compare(left, right) > 0;

    /// <summary>Whether <paramref name="left"/> sorts after or equals <paramref name="right"/>.</summary>
    public static bool operator >=(SemanticId<TSelf>? left, SemanticId<TSelf>? right) => Compare(left, right) >= 0;

    /// <summary>Returns <see cref="Value"/>, such as <c>orders/123</c>.</summary>
    public sealed override string ToString() => Value;

    private static int Compare(SemanticId<TSelf>? left, SemanticId<TSelf>? right) =>
        left is null ? (right is null ? 0 : -1) : right is null ? 1 : string.CompareOrdinal(left.Value, right.Value);

    private static bool TryParseCore(string? value, bool allowLocalId, [MaybeNullWhen(false)] out TSelf id, out string error)
    {
        id = null;
        if (value is null)
        {
            error = $"Cannot parse null as {typeof(TSelf).Name}.";
            return false;
        }

        var prefix = TSelf.Prefix;
        var separator = TSelf.Separator;
        var span = value.AsSpan();
        var separatorIndex = span.IndexOf(separator);

        ReadOnlySpan<char> localId;
        if (separatorIndex < 0)
        {
            if (!allowLocalId)
            {
                error = $"'{value}' is not a {typeof(TSelf).Name}: expected '{prefix}{separator}<id>'.";
                return false;
            }

            localId = span;
        }
        else
        {
            if (!span[..separatorIndex].SequenceEqual(prefix))
            {
                error = $"'{value}' is not a {typeof(TSelf).Name}: the prefix must be '{prefix}'.";
                return false;
            }

            localId = span[(separatorIndex + 1)..];
        }

        var localError = SemanticIdFormat.ValidateLocalId(localId, separator);
        if (localError is not null)
        {
            error = $"'{value}' is not a {typeof(TSelf).Name}: {localError}";
            return false;
        }

        id = TSelf.Create(separatorIndex < 0 ? value : localId.ToString());
        error = string.Empty;
        return true;
    }
}
