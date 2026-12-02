using Jiper.SemanticIds.NewtonsoftJson;
using Raven.Client.Documents;
using Raven.Client.Documents.Identity;
using Raven.Client.Json.Serialization.NewtonsoftJson;

namespace Jiper.RavenDB.SemanticIds;

/// <summary>Teaches a RavenDB document store to work with semantic IDs.</summary>
public static class DocumentStoreExtensions
{
    /// <summary>
    /// Call before <see cref="IDocumentStore.Initialize"/>. Afterwards:
    /// <list type="bullet">
    /// <item>semantic IDs are stored in documents as strings, such as <c>"customers/7"</c>, and work in queries;</item>
    /// <item>an entity's <c>Id</c> may be a semantic ID type, such as <c>OrderId</c>: RavenDB uses its value as the document ID,
    /// and when it is <see langword="null"/>, generates one (<c>orders/1-A</c>) and assigns it to the entity on <c>Store</c>.</item>
    /// </list>
    /// </summary>
    /// <exception cref="InvalidOperationException">The store is initialized already, or has its own document ID generator.</exception>
    public static DocumentStore UseSemanticIds(this DocumentStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        var conventions = store.Conventions;
        if (conventions.AsyncDocumentIdGenerator is not null)
        {
            throw new InvalidOperationException(
                "UseSemanticIds must be called before Initialize() and replaces the document ID generator; this store already has one.");
        }

        var serialization = conventions.Serialization as NewtonsoftJsonSerializationConventions ?? new NewtonsoftJsonSerializationConventions();
        var customizeSerializer = serialization.CustomizeJsonSerializer;
        var customizeDeserializer = serialization.CustomizeJsonDeserializer;
        serialization.CustomizeJsonSerializer = serializer =>
        {
            customizeSerializer?.Invoke(serializer);
            serializer.AddSemanticIds();
        };
        serialization.CustomizeJsonDeserializer = serializer =>
        {
            customizeDeserializer?.Invoke(serializer);
            serializer.AddSemanticIds();
        };
        conventions.Serialization = serialization;

        var identities = new SemanticIdentityProperties(conventions.FindIdentityProperty);
        conventions.FindIdentityProperty = identities.IsStringIdentity;

        var hiLo = new Lazy<AsyncMultiDatabaseHiLoIdGenerator>(() => new AsyncMultiDatabaseHiLoIdGenerator(store));
        conventions.AsyncDocumentIdGenerator = (database, entity) => identities.GetOrAssignIdAsync(
            entity,
            () => hiLo.Value.GenerateDocumentIdAsync(database, entity));
        store.BeforeDispose += (_, _) =>
        {
            if (hiLo.IsValueCreated)
            {
                hiLo.Value.ReturnUnusedRange().GetAwaiter().GetResult();
            }
        };

        return store;
    }
}
