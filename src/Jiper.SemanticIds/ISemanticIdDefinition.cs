namespace Jiper.SemanticIds;

/// <summary>
/// Describes an ID type: its prefix, its separator and how to create an instance.
/// The source generator implements it for every type marked with <see cref="SemanticIdAttribute"/>.
/// </summary>
/// <typeparam name="TSelf">The ID type itself.</typeparam>
public interface ISemanticIdDefinition<TSelf>
    where TSelf : SemanticId<TSelf>, ISemanticIdDefinition<TSelf>
{
    /// <summary>The prefix, such as <c>orders</c>. It must not be empty and must not contain the separator.</summary>
    static abstract string Prefix { get; }

    /// <summary>The character between the prefix and the local part. <c>/</c> by default, which is what RavenDB uses.</summary>
    static virtual char Separator => SemanticIdFormat.DefaultSeparator;

    /// <summary>Creates the ID from a local part. The library calls it only with a local part it has already validated.</summary>
    static abstract TSelf Create(string localId);

    /// <summary>Generates a new local part for <see cref="SemanticId{TSelf}.New"/>. A version 7 GUID by default.</summary>
    static virtual string NewLocalId() => SemanticIdFormat.NewSortableLocalId();
}
