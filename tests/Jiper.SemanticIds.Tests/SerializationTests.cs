using System.ComponentModel;
using System.Text.Json;
using Jiper.SemanticIds.NewtonsoftJson;
using Newtonsoft.Json;

namespace Jiper.SemanticIds.Tests;

public class SerializationTests
{
    private sealed record Order(OrderId Id, CustomerId? CustomerId, Dictionary<CustomerId, int> Points);

    private static readonly Order Sample = new(
        OrderId.FromLocalId("1-A"),
        CustomerId.FromLocalId("7"),
        new() { [CustomerId.FromLocalId("7")] = 10 });

    private const string SampleJson = """{"Id":"orders/1-A","CustomerId":"customers/7","Points":{"customers/7":10}}""";

    [Fact]
    public void System_Text_Json_writes_and_reads_ids_as_strings_without_any_setup()
    {
        var json = System.Text.Json.JsonSerializer.Serialize(Sample);

        Assert.Equal(SampleJson, json);
        var back = System.Text.Json.JsonSerializer.Deserialize<Order>(json)!;
        Assert.Equal(Sample.Id, back.Id);
        Assert.Equal(Sample.CustomerId, back.CustomerId);
        Assert.Equal(10, back.Points[CustomerId.FromLocalId("7")]);
    }

    [Fact]
    public void System_Text_Json_reads_null_as_no_id() =>
        Assert.Null(System.Text.Json.JsonSerializer.Deserialize<Order>("""{"Id":"orders/1","CustomerId":null,"Points":{}}""")!.CustomerId);

    [Fact]
    public void System_Text_Json_refuses_an_id_of_another_type() =>
        Assert.Throws<System.Text.Json.JsonException>(() => System.Text.Json.JsonSerializer.Deserialize<Order>("""{"Id":"customers/1","Points":{}}"""));

    [Fact]
    public void System_Text_Json_handles_a_type_derived_by_hand_through_the_factory()
    {
        var options = new JsonSerializerOptions { Converters = { new SemanticIdJsonConverterFactory() } };

        Assert.Equal("\"handmade/1\"", System.Text.Json.JsonSerializer.Serialize(HandmadeId.Parse("1"), options));
        Assert.Equal(HandmadeId.Parse("1"), System.Text.Json.JsonSerializer.Deserialize<HandmadeId>("\"handmade/1\"", options));
    }

    [Fact]
    public void Newtonsoft_writes_and_reads_ids_as_strings()
    {
        var settings = new JsonSerializerSettings().AddSemanticIds();

        var json = JsonConvert.SerializeObject(Sample, settings);

        Assert.Equal(SampleJson, json);
        var back = JsonConvert.DeserializeObject<Order>(json, settings)!;
        Assert.Equal(Sample.Id, back.Id);
        Assert.Equal(10, back.Points[CustomerId.FromLocalId("7")]);
    }

    [Fact]
    public void Newtonsoft_refuses_an_id_of_another_type() =>
        Assert.Throws<JsonSerializationException>(() =>
            JsonConvert.DeserializeObject<Order>("""{"Id":"customers/1"}""", new JsonSerializerSettings().AddSemanticIds()));

    [Theory]
    [InlineData(typeof(OrderId), "orders/3")]
    [InlineData(typeof(HandmadeId), "handmade/3")]
    public void TypeConverter_converts_from_and_to_strings(Type type, string value)
    {
        var converter = TypeDescriptor.GetConverter(type);

        Assert.True(converter.CanConvertFrom(typeof(string)));
        var id = converter.ConvertFromInvariantString(value);
        Assert.IsType(type, id);
        Assert.Equal(value, converter.ConvertToInvariantString(id));
        Assert.False(converter.IsValid("nope/3"));
    }
}
