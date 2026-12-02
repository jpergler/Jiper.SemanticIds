using Jiper.SemanticIds.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Jiper.SemanticIds.Tests;

public sealed class EntityFrameworkCoreTests : IAsyncLifetime
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");

    public async ValueTask InitializeAsync()
    {
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var db = CreateContext();
        await db.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync() => await connection.DisposeAsync();

    [Fact]
    public async Task Ids_work_as_keys_foreign_keys_and_in_queries()
    {
        var customer = new Customer { Id = CustomerId.FromLocalId("alice"), Name = "Alice" };
        var order = new Order { Id = OrderId.New(), CustomerId = customer.Id };
        await using (var db = CreateContext())
        {
            db.Add(customer);
            db.Add(order);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using (var db = CreateContext())
        {
            var aliceId = CustomerId.Parse("alice");
            var found = await db.Orders.Include(o => o.Customer).SingleAsync(o => o.CustomerId == aliceId, TestContext.Current.CancellationToken);

            Assert.Equal(order.Id, found.Id);
            Assert.Equal("Alice", found.Customer!.Name);
            Assert.Equal(order, await db.Orders.FindAsync([order.Id], TestContext.Current.CancellationToken), new OrderIdComparer());
        }
    }

    [Fact]
    public async Task Ids_are_stored_as_their_full_value()
    {
        await using var db = CreateContext();
        db.Add(new Customer { Id = CustomerId.FromLocalId("bob"), Name = "Bob" });
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var stored = await db.Database.SqlQueryRaw<string>("SELECT Id AS Value FROM Customers").SingleAsync(TestContext.Current.CancellationToken);

        Assert.Equal("customers/bob", stored);
    }

    private ShopContext CreateContext() => new(new DbContextOptionsBuilder<ShopContext>().UseSqlite(connection).Options);

    private sealed class OrderIdComparer : IEqualityComparer<Order?>
    {
        public bool Equals(Order? x, Order? y) => x?.Id == y?.Id;

        public int GetHashCode(Order obj) => obj.Id.GetHashCode();
    }

    private sealed class ShopContext(DbContextOptions<ShopContext> options) : DbContext(options)
    {
        public DbSet<Customer> Customers => Set<Customer>();

        public DbSet<Order> Orders => Set<Order>();

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
            configurationBuilder.AddSemanticIds(typeof(OrderId).Assembly);
    }

    private sealed class Customer
    {
        public required CustomerId Id { get; init; }

        public required string Name { get; init; }
    }

    private sealed class Order
    {
        public required OrderId Id { get; init; }

        public required CustomerId CustomerId { get; init; }

        public Customer? Customer { get; init; }
    }
}
