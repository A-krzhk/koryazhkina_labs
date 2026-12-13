using SandwichOrders.Api.Domain;
using Xunit;

namespace SandwichOrders.Tests;

public sealed class PricingTests
{
    private static readonly Guid StoreId = Guid.NewGuid();
    private static readonly MenuItem Item = new()
    {
        Id = Guid.NewGuid(), StoreId = StoreId, Name = "Сэндвич", PriceMinor = 30000, Available = true
    };
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);
    private static PricingService Pricing(params IPriceRule[] additional) =>
        new(new IPriceRule[] { new BasePriceRule(), new PercentagePromotionRule() }.Concat(additional));

    private static Promotion Promo(PromotionScope scope, int percent) => new()
    {
        Id = Guid.NewGuid(), StoreId = scope == PromotionScope.Local ? StoreId : null,
        CountryCode = "RU", Scope = scope, DiscountPercent = percent,
        StartsOn = new DateOnly(2020, 1, 1), EndsOn = new DateOnly(2099, 12, 31),
        MenuItems = [new PromotionMenuItem { MenuItemId = Item.Id }]
    };

    private static Order Create(params Promotion[] promotions)
    {
        var input = new OrderInput(StoreId, "student@example.com", "Pickup", "PayOnReceipt",
            [new RequestedItem(Item.Id, 1)]);
        var catalog = new CatalogSnapshot(new Store
        {
            Id = StoreId, Currency = "RUB", CountryCode = "RU", TimeZoneId = "Europe/Moscow"
        }, [Item], promotions);
        var rules = new OrderRules(Pricing());
        rules.Validate(input);
        return rules.Create(input, catalog, Now);
    }

    [Fact]
    public void EqualPrices_SelectNationalPromotion()
    {
        var national = Promo(PromotionScope.National, 15);
        var local = Promo(PromotionScope.Local, 15);
        Assert.Equal(national.Id, Assert.Single(Create(local, national).Items).PromotionId);
    }

    [Fact]
    public void ExpiredForeignCountryAndForeignStorePromotions_DoNotApply()
    {
        var expired = Promo(PromotionScope.National, 90);
        expired.EndsOn = new DateOnly(2025, 1, 1);
        var foreignCountry = Promo(PromotionScope.National, 90);
        foreignCountry.CountryCode = "DE";
        var foreignStore = Promo(PromotionScope.Local, 90);
        foreignStore.StoreId = Guid.NewGuid();
        var line = Assert.Single(Create(expired, foreignCountry, foreignStore).Items);
        Assert.Equal(30000, line.UnitPriceMinor);
        Assert.Null(line.PromotionId);
    }

    [Fact]
    public void PromotionDate_IsEvaluatedInStoreTimeZone()
    {
        var promotion = Promo(PromotionScope.National, 10);
        promotion.StartsOn = promotion.EndsOn = new DateOnly(2026, 12, 14);
        var rules = new OrderRules(Pricing());
        var input = new OrderInput(StoreId, "student@example.com", "Pickup", "PayOnReceipt", [new(Item.Id, 1)]);
        var snapshot = new CatalogSnapshot(new Store
        {
            Id = StoreId, Currency = "RUB", CountryCode = "RU", TimeZoneId = "Europe/Moscow"
        }, [Item], [promotion]);
        var at2330Utc = new DateTimeOffset(2026, 12, 13, 23, 30, 0, TimeSpan.Zero);
        Assert.Equal(27000, rules.Create(input, snapshot, at2330Utc).TotalMinor);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PriceRules_RespectCommonContract(bool promotional)
    {
        IPriceRule rule = promotional ? new PercentagePromotionRule() : new BasePriceRule();
        var quotes = rule.GetQuotes(Item, [Promo(PromotionScope.National, 10)]).ToArray();
        Assert.NotEmpty(quotes);
        Assert.All(quotes, quote => Assert.InRange(quote.UnitPriceMinor, 0, Item.PriceMinor));
        // Both implementations also accept an empty promotion list.
        Assert.All(rule.GetQuotes(Item, []), quote => Assert.InRange(quote.UnitPriceMinor, 0, Item.PriceMinor));
    }

    [Fact]
    public void NewRule_ExtendsPricingWithoutChangingPricingService()
    {
        Assert.Equal(10000, Pricing(new TestPriceRule()).Calculate(Item, []).UnitPriceMinor);
    }

    [Fact]
    public void PercentageRule_DoesNotOverflowForLargeValidMenuPrice()
    {
        var expensive = new MenuItem { Id = Item.Id, PriceMinor = long.MaxValue };
        var quote = Assert.Single(new PercentagePromotionRule()
            .GetQuotes(expensive, [Promo(PromotionScope.National, 10)]));
        Assert.Equal(8301034833169298226L, quote.UnitPriceMinor);
    }

    private sealed class TestPriceRule : IPriceRule
    {
        public IEnumerable<PriceQuote> GetQuotes(MenuItem item, IReadOnlyList<Promotion> promotions) =>
            [new PriceQuote(Math.Min(10000, item.PriceMinor), null, 2)];
    }
}
