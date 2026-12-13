namespace SandwichOrders.Api.Domain;

public sealed record PriceQuote(long UnitPriceMinor, Guid? PromotionId, int Priority);

// Every rule returns valid nonnegative prices no greater than the menu price.
// An empty result means that this rule does not apply to the given item.
public interface IPriceRule
{
    IEnumerable<PriceQuote> GetQuotes(MenuItem item, IReadOnlyList<Promotion> promotions);
}

public sealed class BasePriceRule : IPriceRule
{
    public IEnumerable<PriceQuote> GetQuotes(MenuItem item, IReadOnlyList<Promotion> promotions)
    {
        yield return new PriceQuote(item.PriceMinor, null, 2);
    }
}

public sealed class PercentagePromotionRule : IPriceRule
{
    public IEnumerable<PriceQuote> GetQuotes(MenuItem item, IReadOnlyList<Promotion> promotions)
    {
        foreach (var promotion in promotions.Where(p =>
            p.DiscountPercent is >= 1 and <= 100 &&
            p.MenuItems.Any(link => link.MenuItemId == item.Id)))
        {
            var price = (long)((decimal)item.PriceMinor * (100 - promotion.DiscountPercent) / 100);
            yield return new PriceQuote(price, promotion.Id,
                promotion.Scope == PromotionScope.National ? 0 : 1);
        }
    }
}

public sealed class PricingService(IEnumerable<IPriceRule> rules)
{
    public PriceQuote Calculate(MenuItem item, IReadOnlyList<Promotion> promotions) =>
        rules.SelectMany(rule => rule.GetQuotes(item, promotions))
            .OrderBy(quote => quote.UnitPriceMinor)
            .ThenBy(quote => quote.Priority)
            .ThenBy(quote => quote.PromotionId)
            .First();
}
