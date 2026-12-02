using Newtonsoft.Json;

namespace Jiper.SemanticIds.NewtonsoftJson;

/// <summary>Registers semantic IDs with Newtonsoft.Json.</summary>
public static class JsonSerializerSettingsExtensions
{
    /// <summary>Adds <see cref="SemanticIdNewtonsoftJsonConverter"/>, unless it is there already.</summary>
    public static JsonSerializerSettings AddSemanticIds(this JsonSerializerSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (!settings.Converters.OfType<SemanticIdNewtonsoftJsonConverter>().Any())
        {
            settings.Converters.Add(new SemanticIdNewtonsoftJsonConverter());
        }

        return settings;
    }

    /// <summary>Adds <see cref="SemanticIdNewtonsoftJsonConverter"/>, unless it is there already.</summary>
    public static JsonSerializer AddSemanticIds(this JsonSerializer serializer)
    {
        ArgumentNullException.ThrowIfNull(serializer);
        if (!serializer.Converters.OfType<SemanticIdNewtonsoftJsonConverter>().Any())
        {
            serializer.Converters.Add(new SemanticIdNewtonsoftJsonConverter());
        }

        return serializer;
    }
}
