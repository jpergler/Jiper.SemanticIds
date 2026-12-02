using System.Collections.Concurrent;
using System.Reflection;
using Jiper.SemanticIds;

namespace Jiper.RavenDB.SemanticIds;

/// <summary>
/// RavenDB accepts only a string identity property. A semantic ID identity is therefore hidden from RavenDB, stored as an ordinary
/// field, and its value is handed to RavenDB as the document ID through the document ID generator.
/// </summary>
internal sealed class SemanticIdentityProperties(Func<MemberInfo, bool> isIdentity)
{
    private readonly ConcurrentDictionary<Type, PropertyInfo?> cache = new();

    public bool IsStringIdentity(MemberInfo member) => isIdentity(member) && !IsSemanticIdMember(member);

    public async Task<string> GetOrAssignIdAsync(object entity, Func<Task<string>> generate)
    {
        var property = cache.GetOrAdd(entity.GetType(), FindSemanticIdentity);
        if (property is null)
        {
            return await generate().ConfigureAwait(false);
        }

        if (property.GetValue(entity) is ISemanticId existing)
        {
            return existing.Value;
        }

        var generated = await generate().ConfigureAwait(false);
        var descriptor = SemanticIdDescriptor.For(property.PropertyType);
        if (!descriptor.TryParse(generated, out var id) || id.Value != generated)
        {
            throw new InvalidOperationException(
                $"RavenDB generated the ID '{generated}' for {entity.GetType().Name}, which is not a {property.PropertyType.Name} " +
                $"(prefix '{descriptor.Prefix}'). Give the collection the same name as the prefix, or assign the ID before storing the entity.");
        }

        property.SetValue(entity, id);
        return generated;
    }

    private PropertyInfo? FindSemanticIdentity(Type type)
    {
        var property = type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .FirstOrDefault(p => isIdentity(p) && IsSemanticIdMember(p));
        if (property is { CanWrite: false })
        {
            throw new InvalidOperationException($"{type.Name}.{property.Name} must have a setter (it may be private or init) so RavenDB can assign a generated ID.");
        }

        return property;
    }

    private static bool IsSemanticIdMember(MemberInfo member) => member switch
    {
        PropertyInfo p => SemanticIdDescriptor.IsSemanticIdType(p.PropertyType),
        FieldInfo f => SemanticIdDescriptor.IsSemanticIdType(f.FieldType),
        _ => false,
    };
}
