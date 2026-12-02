using Jiper.SemanticIds.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Jiper.SemanticIds.Sample;

public sealed class Customer
{
    public required CustomerId Id { get; init; }

    public required string Name { get; set; }
}

public sealed class Order
{
    public OrderId Id { get; init; } = OrderId.New();

    public required CustomerId CustomerId { get; init; }

    public required string Item { get; init; }
}

public sealed class ShopDbContext(DbContextOptions<ShopDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<Order> Orders => Set<Order>();

    // one line registers every ID type of the assembly: stored as "orders/…", usable as keys and in queries
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.AddSemanticIds(typeof(OrderId).Assembly);

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<Order>().HasOne<Customer>().WithMany().HasForeignKey(o => o.CustomerId);
}

/// <summary>
/// Methods take the ID type they mean. Passing a CustomerId where an OrderId belongs does not compile,
/// which is the point of typed IDs over strings.
/// </summary>
public sealed class OrderService(ShopDbContext db)
{
    public Task<Order?> FindAsync(OrderId id, CancellationToken cancellationToken) =>
        db.Orders.SingleOrDefaultAsync(o => o.Id == id, cancellationToken);

    public Task<List<Order>> ForCustomerAsync(CustomerId customerId, CancellationToken cancellationToken) =>
        db.Orders.Where(o => o.CustomerId == customerId).OrderBy(o => o.Id).ToListAsync(cancellationToken);

    public async Task<Order?> PlaceAsync(CustomerId customerId, string item, CancellationToken cancellationToken)
    {
        if (await db.Customers.FindAsync([customerId], cancellationToken) is null)
        {
            return null;
        }

        var order = new Order { CustomerId = customerId, Item = item };
        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);
        return order;
    }
}
