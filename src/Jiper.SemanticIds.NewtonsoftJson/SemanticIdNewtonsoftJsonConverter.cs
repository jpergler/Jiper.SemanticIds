using Newtonsoft.Json;

namespace Jiper.SemanticIds.NewtonsoftJson;

/// <summary>
/// Reads and writes every semantic ID type as a JSON string with its full value, such as <c>"orders/123"</c>.
/// Dictionary keys need nothing extra: Newtonsoft.Json converts them with the ID's type converter.
/// </summary>
public sealed class SemanticIdNewtonsoftJsonConverter : JsonConverter
{
    /// <inheritdoc />
    public override bool CanConvert(Type objectType) => SemanticIdDescriptor.IsSemanticIdType(objectType);

    /// <inheritdoc />
    public override object? ReadJson(JsonReader reader, Type objectType, object? existingValue, JsonSerializer serializer)
    {
        ArgumentNullException.ThrowIfNull(reader);
        return reader.TokenType switch
        {
            JsonToken.Null => null,
            JsonToken.String => SemanticIdDescriptor.For(objectType).TryParse((string?)reader.Value, out var id)
                ? id
                : throw new JsonSerializationException($"'{reader.Value}' is not a valid {objectType.Name}."),
            _ => throw new JsonSerializationException($"Expected a string for {objectType.Name}, got {reader.TokenType}."),
        };
    }

    /// <inheritdoc />
    public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        if (value is ISemanticId id)
        {
            writer.WriteValue(id.Value);
        }
        else
        {
            writer.WriteNull();
        }
    }
}
