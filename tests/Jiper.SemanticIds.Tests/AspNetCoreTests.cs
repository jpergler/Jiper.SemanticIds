using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Jiper.SemanticIds.Tests;

public sealed class AspNetCoreTests : IAsyncLifetime
{
    private WebApplication app = null!;
    private HttpClient client = null!;

    public async ValueTask InitializeAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseTestServer();
        builder.Services.AddControllers().AddApplicationPart(typeof(OrdersController).Assembly);
        app = builder.Build();

        app.MapGet("/minimal/orders/{id}", (OrderId id) => Results.Ok(new OrderDto(id, "minimal")));
        app.MapGet("/minimal/orders", (OrderId? id) => Results.Ok(id?.Value ?? "none"));
        app.MapPost("/minimal/orders", (OrderDto order) => Results.Ok(order));
        app.MapControllers();

        await app.StartAsync(TestContext.Current.CancellationToken);
        client = app.GetTestClient();
    }

    public async ValueTask DisposeAsync()
    {
        client.Dispose();
        await app.DisposeAsync();
    }

    // ASP.NET Core leaves %2F encoded in route values, so a route carries the local part: /orders/123
    [Theory]
    [InlineData("/minimal/orders/123")]
    [InlineData("/mvc/orders/123")]
    public async Task A_route_value_binds_from_the_local_part(string url)
    {
        var order = await client.GetFromJsonAsync<OrderDto>(url, TestContext.Current.CancellationToken);

        Assert.Equal(OrderId.FromLocalId("123"), order!.Id);
    }

    [Theory]
    [InlineData("/minimal/orders?id=orders/5", "orders/5")]
    [InlineData("/minimal/orders?id=5", "orders/5")]
    [InlineData("/minimal/orders", "none")]
    [InlineData("/mvc/orders?id=orders%2F5", "orders/5")]
    [InlineData("/mvc/orders", "none")]
    public async Task A_query_value_binds_from_either_form_and_may_be_missing(string url, string expected) =>
        Assert.Equal(expected, await client.GetFromJsonAsync<string>(url, TestContext.Current.CancellationToken));

    [Theory]
    [InlineData("/minimal/orders?id=customers/1")]
    [InlineData("/mvc/orders?id=customers/1")]
    public async Task An_id_of_another_type_is_a_bad_request(string url)
    {
        using var response = await client.GetAsync(new Uri(url, UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_body_binds_with_ids_as_strings()
    {
        using var response = await client.PostAsJsonAsync("/minimal/orders", new { id = "orders/9", note = "body" }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("""{"id":"orders/9","note":"body"}""", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    public sealed record OrderDto(OrderId Id, string Note);
}

[ApiController]
[Route("mvc/orders")]
public sealed class OrdersController : ControllerBase
{
    [HttpGet("{id}")]
#pragma warning disable CA1822 // MVC actions are instance methods
    public AspNetCoreTests.OrderDto Get(OrderId id) => new(id, "mvc");

    [HttpGet]
    [Produces("application/json")]
    public ActionResult<string> Find([FromQuery] OrderId? id) => id?.Value ?? "none";
#pragma warning restore CA1822
}
