using Jiper.SemanticIds;
using Raven.Client.Documents.Session;

namespace Jiper.RavenDB.SemanticIds;

/// <summary>Loads documents by semantic ID.</summary>
public static class DocumentSessionExtensions
{
    /// <summary>Loads the document with the ID <paramref name="id"/>, or returns <see langword="null"/>.</summary>
    public static Task<T?> LoadAsync<T>(this IAsyncDocumentSession session, ISemanticId id, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(id);
        return session.LoadAsync<T>(id.Value, cancellationToken)!;
    }

    /// <summary>Loads the documents with the given IDs; missing ones map to <see langword="null"/>.</summary>
    public static async Task<Dictionary<TId, T?>> LoadAsync<TId, T>(this IAsyncDocumentSession session, IEnumerable<TId> ids, CancellationToken cancellationToken = default)
        where TId : SemanticId<TId>, ISemanticIdDefinition<TId>
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(ids);
        var loaded = await session.LoadAsync<T>(ids.Select(id => id.Value), cancellationToken).ConfigureAwait(false);
        return loaded.ToDictionary(pair => SemanticId<TId>.ParseExact(pair.Key), pair => (T?)pair.Value);
    }

    /// <summary>Loads the document with the ID <paramref name="id"/>, or returns <see langword="null"/>.</summary>
    public static T? Load<T>(this IDocumentSession session, ISemanticId id)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(id);
        return session.Load<T>(id.Value);
    }
}
