using Microsoft.EntityFrameworkCore;
using SandwichOrders.Api.Application;
using SandwichOrders.Api.Domain;
using SandwichOrders.Api.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddDbContext<OrdersDbContext>(options =>
{
    if (builder.Configuration["Database:Provider"] == "PostgreSql")
        options.UseNpgsql(builder.Configuration.GetConnectionString("Orders"));
    else
        options.UseSqlite(builder.Configuration.GetConnectionString("Orders") ?? "Data Source=orders.db");
});
builder.Services.AddScoped<EfOrderRepository>();
builder.Services.AddScoped<ICatalogReader>(services => services.GetRequiredService<EfOrderRepository>());
builder.Services.AddScoped<IOrderWriter>(services => services.GetRequiredService<EfOrderRepository>());
builder.Services.AddScoped<OrderApplicationService>();
builder.Services.AddScoped<OrderRules>();
builder.Services.AddScoped<PricingService>();
builder.Services.AddSingleton<IPriceRule, BasePriceRule>();
builder.Services.AddSingleton<IPriceRule, PercentagePromotionRule>();
builder.Services.AddSingleton(TimeProvider.System);

var app = builder.Build();
using (var scope = app.Services.CreateScope())
    await SeedData.InitializeAsync(scope.ServiceProvider.GetRequiredService<OrdersDbContext>());
app.MapControllers();
app.Run();

public partial class Program { }
