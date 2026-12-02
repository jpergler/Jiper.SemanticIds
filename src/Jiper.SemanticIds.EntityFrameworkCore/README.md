# Jiper.SemanticIds.EntityFrameworkCore

Entity Framework Core support for [Jiper.SemanticIds](https://github.com/jpergler/Jiper.SemanticIds). Semantic IDs are stored as strings, such as `orders/123`, and work as keys, foreign keys and in LINQ queries.

```csharp
public sealed class ShopDbContext(DbContextOptions<ShopDbContext> options) : DbContext(options)
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.AddSemanticIds(typeof(OrderId).Assembly);
}
```

`AddSemanticIds` registers every ID type in the given assemblies. To register one type without scanning, use `configurationBuilder.AddSemanticId<OrderId>()`.

EF Core does not generate string keys, so create the ID before you add the entity, for example with `OrderId.New()`.
