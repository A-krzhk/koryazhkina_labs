using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SandwichOrders.Api.Application;
using SandwichOrders.Api.Infrastructure;
using Xunit;

namespace SandwichOrders.Tests;

public sealed class OrdersApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection connection = new("Data Source=:memory:;Foreign Keys=True");

    public OrdersApiFactory() => connection.Open();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseContentRoot(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
            "../../../../../src/SandwichOrders.Api")));
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<OrdersDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<OrdersDbContext>>();
            services.AddDbContext<OrdersDbContext>(options => options.UseSqlite(connection));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) connection.Dispose();
    }
}

public sealed class OrdersApiTests
{
    private static object Request(Guid? itemId = null, int quantity = 2) => new
    {
        storeId = SeedData.StoreId, email = "student@example.com",
        fulfillment = "Pickup", paymentMethod = "PayOnReceipt",
        items = new[] { new { menuItemId = itemId ?? SeedData.AvailableItemId, quantity } }
    };

    [Fact]
    public async Task ValidRequest_PersistsOrderAndLines_WithBestNonStackedDiscount()
    {
        using var factory = new OrdersApiFactory();
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/orders", Request());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<CreateOrderResult>();
        Assert.NotNull(result);
        Assert.Equal(51000, result.TotalMinor); // 30000 * 0.85 * 2; 10% and 15% do not stack.
        Assert.Equal("RUB", result.Currency);
        Assert.Equal("Created", result.Status);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var saved = await db.Orders.Include(x => x.Items).SingleAsync();
        Assert.Equal(result.Number, saved.Number);
        Assert.Equal("PayOnReceipt", saved.PaymentMethod);
        var line = Assert.Single(saved.Items);
        Assert.Equal(25500, line.UnitPriceMinor);
        Assert.Equal(SeedData.LocalPromotionId, line.PromotionId);
        Assert.Equal(2, line.Quantity);
        var item = await db.MenuItems.SingleAsync(x => x.Id == SeedData.AvailableItemId);
        item.PriceMinor = 99999;
        item.Name = "Новое название";
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        line = await db.OrderItems.SingleAsync();
        Assert.Equal(25500, line.UnitPriceMinor);
        Assert.Equal("Сэндвич с сыром", line.NameSnapshot);
    }

    [Fact]
    public async Task TwoRequests_ReturnDifferentNumbers()
    {
        using var factory = new OrdersApiFactory();
        using var client = factory.CreateClient();
        var firstResponse = await client.PostAsJsonAsync("/api/orders", Request());
        var secondResponse = await client.PostAsJsonAsync("/api/orders", Request());
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Created, secondResponse.StatusCode);
        var first = await firstResponse.Content.ReadFromJsonAsync<CreateOrderResult>();
        var second = await secondResponse.Content.ReadFromJsonAsync<CreateOrderResult>();
        Assert.NotEqual(first!.Number, second!.Number);
    }

    [Theory]
    [InlineData("empty")]
    [InlineData("zero")]
    [InlineData("unavailable")]
    [InlineData("foreign-store")]
    [InlineData("invalid-email")]
    [InlineData("delivery")]
    [InlineData("online-payment")]
    [InlineData("duplicate")]
    [InlineData("mixed-invalid")]
    [InlineData("null-line")]
    public async Task InvalidRequest_Returns400_WithoutPartialOrder(string scenario)
    {
        using var factory = new OrdersApiFactory();
        using var client = factory.CreateClient();
        object?[] items = scenario switch
        {
            "empty" => [],
            "unavailable" => [new { menuItemId = SeedData.UnavailableItemId, quantity = 1 }],
            "foreign-store" => [new { menuItemId = SeedData.ForeignItemId, quantity = 1 }],
            "duplicate" => [new { menuItemId = SeedData.AvailableItemId, quantity = 1 },
                            new { menuItemId = SeedData.AvailableItemId, quantity = 2 }],
            "mixed-invalid" => [new { menuItemId = SeedData.AvailableItemId, quantity = 1 },
                                new { menuItemId = SeedData.UnavailableItemId, quantity = 1 }],
            "null-line" => [null],
            _ => [new { menuItemId = SeedData.AvailableItemId, quantity = scenario == "zero" ? 0 : 1 }]
        };
        var response = await client.PostAsJsonAsync("/api/orders", new
        {
            storeId = SeedData.StoreId,
            email = scenario == "invalid-email" ? "not-an-email" : "student@example.com",
            fulfillment = scenario == "delivery" ? "Delivery" : "Pickup",
            paymentMethod = scenario == "online-payment" ? "Online" : "PayOnReceipt",
            items
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        Assert.Equal(0, await db.Orders.CountAsync());
        Assert.Equal(0, await db.OrderItems.CountAsync());
    }

    [Fact]
    public async Task DatabaseConstraintFailure_RollsBackEntireOrder()
    {
        using var factory = new OrdersApiFactory();
        using var client = factory.CreateClient(); // Starts and seeds the real relational database.
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var order = new SandwichOrders.Api.Domain.Order
        {
            Id = Guid.NewGuid(), StoreId = SeedData.StoreId, Number = "atomic-test",
            ContactEmail = "student@example.com", Currency = "RUB", TotalMinor = 30000,
            Items = [new SandwichOrders.Api.Domain.OrderItem
            {
                Id = Guid.NewGuid(), MenuItemId = Guid.NewGuid(), // Invalid FK on purpose.
                NameSnapshot = "Неизвестная позиция", Quantity = 1, UnitPriceMinor = 30000
            }]
        };
        await Assert.ThrowsAsync<DbUpdateException>(() => new EfOrderRepository(db).SaveAsync(order, default));
        db.ChangeTracker.Clear();
        Assert.Empty(await db.Orders.ToListAsync());
        Assert.Empty(await db.OrderItems.ToListAsync());
    }
}
