using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

namespace Jiper.SemanticIds;

/// <summary>
/// Describes an ID type at run time, for code that knows the type only as a <see cref="Type"/>:
/// serializers, ORMs and database clients. Instances are cached per type.
/// </summary>
public abstract class SemanticIdDescriptor
{
    private static readonly ConcurrentDictionary<Type, SemanticIdDescriptor?> Cache = new();

    private protected SemanticIdDescriptor()
    {
    }

    /// <summary>The ID type.</summary>
    public abstract Type IdType { get; }

    /// <summary>The prefix, such as <c>orders</c>.</summary>
    public abstract string Prefix { get; }

    /// <summary>The separator between the prefix and the local part.</summary>
    public abstract char Separator { get; }

    /// <summary>Parses a full ID or its local part; see <see cref="SemanticId{TSelf}.Parse"/>.</summary>
    public abstract ISemanticId Parse(string value);

    /// <summary>Tries to parse a full ID or its local part; see <see cref="SemanticId{TSelf}.TryParse"/>.</summary>
    public abstract bool TryParse([NotNullWhen(true)] string? value, [NotNullWhen(true)] out ISemanticId? id);

    /// <summary>Returns the descriptor of <paramref name="type"/>, or <see langword="null"/> when it is not a semantic ID type.</summary>
    [UnconditionalSuppressMessage("Trimming", "IL2055", Justification = "The type argument satisfies the constraints of SemanticIdDescriptor<>.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Used by reflection-based integrations only; generated converters do not call it.")]
    public static SemanticIdDescriptor? Find(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return Cache.GetOrAdd(type, static t => IsSemanticIdType(t)
            ? (SemanticIdDescriptor)Activator.CreateInstance(typeof(SemanticIdDescriptor<>).MakeGenericType(t))!
            : null);
    }

    /// <summary>Returns the descriptor of <paramref name="type"/>.</summary>
    /// <exception cref="ArgumentException">The type is not a semantic ID type.</exception>
    public static SemanticIdDescriptor For(Type type) =>
        Find(type) ?? throw new ArgumentException($"{type} is not a semantic ID: it does not derive from SemanticId<{type.Name}>.", nameof(type));

    /// <summary>Returns the descriptor of <typeparamref name="TSelf"/> without reflection.</summary>
    public static SemanticIdDescriptor For<TSelf>()
        where TSelf : SemanticId<TSelf>, ISemanticIdDefinition<TSelf> =>
        (SemanticIdDescriptor)Cache.GetOrAdd(typeof(TSelf), static _ => new SemanticIdDescriptor<TSelf>())!;

    /// <summary>Whether <paramref name="type"/> derives from <see cref="SemanticId{TSelf}"/> of itself.</summary>
    public static bool IsSemanticIdType(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        if (type.IsAbstract || type.IsGenericTypeDefinition)
        {
            return false;
        }

        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(SemanticId<>))
            {
                return current.GenericTypeArguments[0] == type;
            }
        }

        return false;
    }
}

internal sealed class SemanticIdDescriptor<TSelf> : SemanticIdDescriptor
    where TSelf : SemanticId<TSelf>, ISemanticIdDefinition<TSelf>
{
    public override Type IdType => typeof(TSelf);

    public override string Prefix => TSelf.Prefix;

    public override char Separator => TSelf.Separator;

    public override ISemanticId Parse(string value) => SemanticId<TSelf>.Parse(value);

    public override bool TryParse([NotNullWhen(true)] string? value, [NotNullWhen(true)] out ISemanticId? id)
    {
        var parsed = SemanticId<TSelf>.TryParse(value, out var typed);
        id = typed;
        return parsed;
    }
}
