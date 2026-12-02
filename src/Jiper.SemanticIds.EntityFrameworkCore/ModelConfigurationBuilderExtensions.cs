using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Microsoft.EntityFrameworkCore;

namespace Jiper.SemanticIds.EntityFrameworkCore;

/// <summary>Registers semantic IDs with Entity Framework Core, in <see cref="DbContext.ConfigureConventions"/>.</summary>
public static class ModelConfigurationBuilderExtensions
{
    /// <summary>
    /// Stores every semantic ID type found in <paramref name="assemblies"/> as a string, wherever it appears in the model:
    /// as a key, a foreign key or an ordinary property.
    /// </summary>
    [RequiresUnreferencedCode("Scans the assemblies for semantic ID types.")]
    [RequiresDynamicCode("Creates value converters for the types it finds.")]
    public static ModelConfigurationBuilder AddSemanticIds(this ModelConfigurationBuilder configurationBuilder, params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);
        ArgumentNullException.ThrowIfNull(assemblies);
        foreach (var type in assemblies.SelectMany(GetLoadableTypes).Where(SemanticIdDescriptor.IsSemanticIdType))
        {
            AddSemanticId(configurationBuilder, type);
        }

        return configurationBuilder;
    }

    /// <summary>Stores <typeparamref name="TSelf"/> as a string wherever it appears in the model.</summary>
    public static ModelConfigurationBuilder AddSemanticId<TSelf>(this ModelConfigurationBuilder configurationBuilder)
        where TSelf : SemanticId<TSelf>, ISemanticIdDefinition<TSelf>
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);
        configurationBuilder.Properties<TSelf>().HaveConversion<SemanticIdValueConverter<TSelf>>();
        return configurationBuilder;
    }

    [RequiresDynamicCode("Creates a value converter type for the ID type.")]
    private static void AddSemanticId(ModelConfigurationBuilder configurationBuilder, Type idType) =>
        configurationBuilder.Properties(idType).HaveConversion(typeof(SemanticIdValueConverter<>).MakeGenericType(idType));

    [RequiresUnreferencedCode("Lists the types of the assembly.")]
    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException e)
        {
            return e.Types.Where(t => t is not null)!;
        }
    }
}
