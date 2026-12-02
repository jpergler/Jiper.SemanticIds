using Jiper.SemanticIds.Sample;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// an in-memory SQLite database that lives as long as the application
var connection = new SqliteConnection("Data Source=:memory:");
connection.Open();
builder.Services.AddDbContext<ShopDbContext>(options => options.UseSqlite(connection));
builder.Services.AddScoped<OrderService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
    db.Database.EnsureCreated();
    db.Customers.Add(new Customer { Id = CustomerId.FromLocalId("alice"), Name = "Alice" });
    db.SaveChanges();
}

// A route carries the local part (/customers/alice); "customers/alice" would need an encoded slash.
app.MapGet("/customers/{id}", async (CustomerId id, ShopDbContext db, CancellationToken ct) =>
    await db.Customers.FindAsync([id], ct) is { } customer ? Results.Ok(customer) : Results.NotFound());

app.MapGet("/customers/{id}/orders", async (CustomerId id, OrderService orders, CancellationToken ct) =>
    Results.Ok(await orders.ForCustomerAsync(id, ct)));

app.MapGet("/orders/{id}", async (OrderId id, OrderService orders, CancellationToken ct) =>
    await orders.FindAsync(id, ct) is { } order ? Results.Ok(order) : Results.NotFound());

// A query string or a JSON body carries the full value, which is what clients store: ?customerId=customers/alice
app.MapGet("/orders", async (CustomerId customerId, OrderService orders, CancellationToken ct) =>
    Results.Ok(await orders.ForCustomerAsync(customerId, ct)));

app.MapPost("/orders", async (PlaceOrder request, OrderService orders, CancellationToken ct) =>
    await orders.PlaceAsync(request.CustomerId, request.Item, ct) is { } order
        ? Results.Created($"/orders/{order.Id.LocalId}", order)
        : Results.Problem($"Customer {request.CustomerId} does not exist.", statusCode: StatusCodes.Status422UnprocessableEntity));

app.Run();

internal sealed record PlaceOrder(CustomerId CustomerId, string Item);
