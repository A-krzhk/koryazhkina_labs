using Microsoft.EntityFrameworkCore;
using SandwichOrders.Api.Domain;

namespace SandwichOrders.Api.Infrastructure;

public static class SeedData
{
    public static readonly Guid StoreId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    public static readonly Guid OtherStoreId = Guid.Parse("00000000-0000-0000-0000-000000000002");
    public static readonly Guid AvailableItemId = Guid.Parse("00000000-0000-0000-0000-000000000101");
    public static readonly Guid UnavailableItemId = Guid.Parse("00000000-0000-0000-0000-000000000102");
    public static readonly Guid ForeignItemId = Guid.Parse("00000000-0000-0000-0000-000000000103");
    public static readonly Guid NationalPromotionId = Guid.Parse("00000000-0000-0000-0000-000000000201");
    public static readonly Guid LocalPromotionId = Guid.Parse("00000000-0000-0000-0000-000000000202");

    public static async Task InitializeAsync(OrdersDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
        if (await db.Stores.AnyAsync()) return;
        db.Stores.AddRange(
            new Store { Id = StoreId, Name = "Учебный магазин", CountryCode = "RU", Currency = "RUB", TimeZoneId = "Europe/Moscow" },
            new Store { Id = OtherStoreId, Name = "Другой магазин", CountryCode = "RU", Currency = "RUB", TimeZoneId = "Europe/Moscow" });
        db.MenuItems.AddRange(
            new MenuItem { Id = AvailableItemId, StoreId = StoreId, Name = "Сэндвич с сыром", PriceMinor = 30000, Available = true },
            new MenuItem { Id = UnavailableItemId, StoreId = StoreId, Name = "Сэндвич с курицей", PriceMinor = 35000, Available = false },
            new MenuItem { Id = ForeignItemId, StoreId = OtherStoreId, Name = "Сэндвич другого магазина", PriceMinor = 25000, Available = true });
        db.Promotions.AddRange(
            CreatePromotion(NationalPromotionId, PromotionScope.National, null, 10),
            CreatePromotion(LocalPromotionId, PromotionScope.Local, StoreId, 15));
        await db.SaveChangesAsync();
    }

    private static Promotion CreatePromotion(Guid id, PromotionScope scope, Guid? storeId, int discount) => new()
    {
        Id = id, Scope = scope, StoreId = storeId, CountryCode = "RU", Title = $"Учебная акция {discount}%",
        DiscountPercent = discount, StartsOn = new DateOnly(2020, 1, 1), EndsOn = new DateOnly(2099, 12, 31),
        MenuItems = [new PromotionMenuItem { PromotionId = id, MenuItemId = AvailableItemId }]
    };
}
