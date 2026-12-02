using Jiper.SemanticIds;
using Raven.Client.Documents;
using Raven.Client.Documents.Linq;
using Raven.TestDriver;

namespace Jiper.RavenDB.SemanticIds.Tests;

[SemanticId("orders")]
public sealed partial record OrderId;

[SemanticId("customers")]
public sealed partial record CustomerId;

[SemanticId("invoices")]
public sealed partial record InvoiceId;

public sealed class Order
{
    public OrderId? Id { get; private set; }

    public required CustomerId CustomerId { get; init; }

    public List<CustomerId> Watchers { get; init; } = [];
}

public sealed class Customer
{
    public CustomerId? Id { get; init; }

    public required string Name { get; init; }
}

// the collection is "Bills", so RavenDB generates "bills/1-A", which is not an InvoiceId
public sealed class Bill
{
    public InvoiceId? Id { get; init; }
}

public sealed class RavenDBTests : RavenTestDriver
{
    protected override void PreInitialize(IDocumentStore documentStore) => ((DocumentStore)documentStore).UseSemanticIds();

    [Fact]
    public async Task A_new_entity_gets_an_id_generated_by_RavenDB()
    {
        using var store = GetDocumentStore();
        var order = new Order { CustomerId = CustomerId.FromLocalId("7") };

        using (var session = store.OpenAsyncSession())
        {
            await session.StoreAsync(order, TestContext.Current.CancellationToken);
            await session.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        Assert.NotNull(order.Id);
        Assert.Matches("^orders/[0-9]+-A$", order.Id.Value);
        using (var session = store.OpenAsyncSession())
        {
            var loaded = await session.LoadAsync<Order>(order.Id, TestContext.Current.CancellationToken);
            Assert.Equal(order.Id, loaded!.Id);
            Assert.Equal(CustomerId.FromLocalId("7"), loaded.CustomerId);
        }
    }

    [Fact]
    public async Task An_assigned_id_becomes_the_document_id()
    {
        using var store = GetDocumentStore();
        var customer = new Customer { Id = CustomerId.FromLocalId("alice"), Name = "Alice" };

        using (var session = store.OpenAsyncSession())
        {
            await session.StoreAsync(customer, TestContext.Current.CancellationToken);
            await session.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        using (var session = store.OpenAsyncSession())
        {
            var loaded = await session.LoadAsync<Customer>("customers/alice", TestContext.Current.CancellationToken);
            Assert.Equal("Alice", loaded!.Name);
            Assert.Equal(customer.Id, loaded.Id);
        }
    }

    [Fact]
    public async Task References_are_stored_as_strings_and_work_in_queries()
    {
        using var store = GetDocumentStore();
        var alice = CustomerId.FromLocalId("alice");
        var bob = CustomerId.FromLocalId("bob");
        using (var session = store.OpenAsyncSession())
        {
            await session.StoreAsync(new Order { CustomerId = alice, Watchers = [bob] }, TestContext.Current.CancellationToken);
            await session.StoreAsync(new Order { CustomerId = bob }, TestContext.Current.CancellationToken);
            await session.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        using (var session = store.OpenAsyncSession())
        {
            var byCustomer = await session.Query<Order>().Customize(x => x.WaitForNonStaleResults())
                .Where(o => o.CustomerId == alice).ToListAsync(TestContext.Current.CancellationToken);
            var byWatcher = await session.Query<Order>().Customize(x => x.WaitForNonStaleResults())
                .Where(o => o.Watchers.Contains(bob)).ToListAsync(TestContext.Current.CancellationToken);
            var orderId = byCustomer[0].Id;
            var byId = await session.Query<Order>().Customize(x => x.WaitForNonStaleResults())
                .Where(o => o.Id == orderId).ToListAsync(TestContext.Current.CancellationToken);
            var raw = await session.Advanced.AsyncRawQuery<RawOrder>("from Orders where CustomerId = 'customers/alice' select CustomerId")
                .ToListAsync(TestContext.Current.CancellationToken);

            Assert.Equal(alice, Assert.Single(byCustomer).CustomerId);
            Assert.Equal(alice, Assert.Single(byWatcher).CustomerId);
            Assert.Single(byId);
            Assert.Equal("customers/alice", Assert.Single(raw).CustomerId);
        }
    }

    [Fact]
    public async Task Several_documents_load_by_their_ids()
    {
        using var store = GetDocumentStore();
        using (var session = store.OpenAsyncSession())
        {
            await session.StoreAsync(new Customer { Id = CustomerId.FromLocalId("a"), Name = "A" }, TestContext.Current.CancellationToken);
            await session.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        using (var session = store.OpenAsyncSession())
        {
            var loaded = await session.LoadAsync<CustomerId, Customer>(
                [CustomerId.FromLocalId("a"), CustomerId.FromLocalId("missing")], TestContext.Current.CancellationToken);

            Assert.Equal("A", loaded[CustomerId.FromLocalId("a")]!.Name);
            Assert.Null(loaded[CustomerId.FromLocalId("missing")]);
        }
    }

    [Fact]
    public async Task A_generated_id_that_does_not_fit_the_id_type_is_refused()
    {
        using var store = GetDocumentStore();
        using var session = store.OpenAsyncSession();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => session.StoreAsync(new Bill(), TestContext.Current.CancellationToken));

        Assert.Contains("bills/", error.Message, StringComparison.Ordinal);
    }

    private sealed class RawOrder
    {
        public string? CustomerId { get; init; }
    }
}
