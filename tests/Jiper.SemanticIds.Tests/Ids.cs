namespace Jiper.SemanticIds.Tests;

[SemanticId("orders")]
public sealed partial record OrderId;

[SemanticId("customers")]
public sealed partial record CustomerId;

[SemanticId("tickets", Separator = ':')]
public sealed partial record TicketId;

// derived by hand, without the generator: the base type's TypeConverter applies, JSON needs the factory
public sealed record HandmadeId : SemanticId<HandmadeId>, ISemanticIdDefinition<HandmadeId>
{
    private HandmadeId(string localId)
        : base(localId)
    {
    }

    public static string Prefix => "handmade";

    static HandmadeId ISemanticIdDefinition<HandmadeId>.Create(string localId) => new(localId);
}
