namespace Jiper.SemanticIds.Tests;

public class SemanticIdTests
{
    [Fact]
    public void Parse_accepts_the_full_value()
    {
        var id = OrderId.Parse("orders/123");

        Assert.Equal("orders/123", id.Value);
        Assert.Equal("123", id.LocalId);
        Assert.Equal("orders", OrderId.Prefix);
        Assert.Equal("orders", ((ISemanticId)id).Prefix);
    }

    [Fact]
    public void Parse_accepts_the_local_part_alone() =>
        Assert.Equal(OrderId.Parse("orders/123"), OrderId.Parse("123"));

    [Fact]
    public void Parse_accepts_ids_generated_by_RavenDB() =>
        Assert.Equal("1-A", OrderId.Parse("orders/1-A").LocalId);

    [Theory]
    [InlineData("customers/123")]
    [InlineData("Orders/123")]
    [InlineData("orders/")]
    [InlineData("")]
    [InlineData("orders/1/2")]
    [InlineData("orders/1 2")]
    [InlineData("/123")]
    public void Parse_refuses_values_that_are_not_ids_of_the_type(string value)
    {
        Assert.Throws<FormatException>(() => OrderId.Parse(value));
        Assert.False(OrderId.TryParse(value, out _));
    }

    [Fact]
    public void TryParse_refuses_null()
    {
        Assert.False(OrderId.TryParse(null, out var id));
        Assert.Null(id);
    }

    [Fact]
    public void ParseExact_refuses_the_local_part_alone()
    {
        Assert.Equal("orders/123", OrderId.ParseExact("orders/123").Value);
        Assert.Throws<FormatException>(() => OrderId.ParseExact("123"));
        Assert.False(OrderId.TryParseExact("123", out _));
    }

    [Fact]
    public void FromLocalId_builds_the_full_value() =>
        Assert.Equal("orders/42", OrderId.FromLocalId("42").Value);

    [Fact]
    public void FromLocalId_refuses_a_full_value() =>
        Assert.Throws<ArgumentException>(() => OrderId.FromLocalId("orders/42"));

    [Fact]
    public void New_creates_valid_ids_that_sort_by_creation_time()
    {
        var first = OrderId.New();
        Thread.Sleep(2);
        var second = OrderId.New();

        Assert.Equal(first, OrderId.ParseExact(first.Value));
        Assert.Equal(32, first.LocalId.Length);
        Assert.True(first < second);
    }

    [Fact]
    public void Ids_compare_by_value_and_type()
    {
        Assert.Equal(OrderId.Parse("orders/1"), OrderId.FromLocalId("1"));
        Assert.Equal(OrderId.Parse("orders/1").GetHashCode(), OrderId.FromLocalId("1").GetHashCode());
        Assert.True(OrderId.Parse("orders/1") == OrderId.FromLocalId("1"));
        Assert.False(OrderId.FromLocalId("1").Equals(CustomerId.FromLocalId("1")));
    }

    [Fact]
    public void Ids_sort_ordinally_by_value()
    {
        var ids = new[] { OrderId.FromLocalId("b"), OrderId.FromLocalId("B"), OrderId.FromLocalId("a") };

        Assert.Equal(["orders/B", "orders/a", "orders/b"], ids.Order().Select(id => id.Value));
    }

    [Fact]
    public void ToString_returns_the_value() =>
        Assert.Equal("orders/7", $"{OrderId.FromLocalId("7")}");

    [Fact]
    public void A_custom_separator_is_used_for_parsing_and_printing()
    {
        var id = TicketId.Parse("tickets:9");

        Assert.Equal("9", id.LocalId);
        Assert.Equal("tickets:9", id.ToString());
        Assert.False(TicketId.TryParse("orders:9", out _));
    }

    [Fact]
    public void A_type_derived_by_hand_behaves_the_same() =>
        Assert.Equal("handmade/1", HandmadeId.Parse("1").Value);

    [Fact]
    public void Descriptor_describes_an_id_type_known_only_at_run_time()
    {
        var runtimeType = Type.GetType("Jiper.SemanticIds.Tests.CustomerId")!;
        var descriptor = SemanticIdDescriptor.For(runtimeType);

        Assert.Equal("customers", descriptor.Prefix);
        Assert.Equal('/', descriptor.Separator);
        Assert.Equal(CustomerId.FromLocalId("5"), descriptor.Parse("customers/5"));
        Assert.Null(SemanticIdDescriptor.Find(typeof(string)));
        Assert.False(SemanticIdDescriptor.IsSemanticIdType(typeof(SemanticId<OrderId>)));
    }
}
