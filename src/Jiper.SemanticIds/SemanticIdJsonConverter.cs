using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Jiper.SemanticIds;

/// <summary>
/// Reads and writes <typeparamref name="TSelf"/> as a JSON string with its full value, such as <c>"orders/123"</c>,
/// also as a dictionary key. The source generator attaches it to the ID type.
/// </summary>
/// <typeparam name="TSelf">The ID type.</typeparam>
public sealed class SemanticIdJsonConverter<TSelf> : JsonConverter<TSelf>
    where TSelf : SemanticId<TSelf>, ISemanticIdDefinition<TSelf>
{
    /// <inheritdoc />
    public override TSelf? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException($"Expected a string for {typeof(TSelf).Name}, got {reader.TokenType}.");
        }

        return Parse(reader.GetString());
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, TSelf value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(value);
        writer.WriteStringValue(value.Value);
    }

    /// <inheritdoc />
    public override TSelf ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        Parse(reader.GetString());

    /// <inheritdoc />
    public override void WriteAsPropertyName(Utf8JsonWriter writer, [DisallowNull] TSelf value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(value);
        writer.WritePropertyName(value.Value);
    }

    private static TSelf Parse(string? value) =>
        SemanticId<TSelf>.TryParse(value, out var id)
            ? id
            : throw new JsonException($"'{value}' is not a valid {typeof(TSelf).Name}; expected '{TSelf.Prefix}{TSelf.Separator}<id>'.");
}

/// <summary>
/// Creates <see cref="SemanticIdJsonConverter{TSelf}"/> for every ID type. Generated ID types do not need it;
/// add it to <see cref="JsonSerializerOptions.Converters"/> for ID types derived by hand without the attribute.
/// </summary>
public sealed class SemanticIdJsonConverterFactory : JsonConverterFactory
{
    /// <inheritdoc />
    public override bool CanConvert(Type typeToConvert) => SemanticIdDescriptor.IsSemanticIdType(typeToConvert);

    /// <inheritdoc />
    [UnconditionalSuppressMessage("Trimming", "IL2055", Justification = "The type argument is a semantic ID type, checked by CanConvert.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Generated ID types carry their own converter and do not reach the factory.")]
    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
        (JsonConverter)Activator.CreateInstance(typeof(SemanticIdJsonConverter<>).MakeGenericType(typeToConvert))!;
}
