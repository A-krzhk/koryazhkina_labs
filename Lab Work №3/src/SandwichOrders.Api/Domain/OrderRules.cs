using System.Net.Mail;

namespace SandwichOrders.Api.Domain;

public sealed record RequestedItem(Guid MenuItemId, int Quantity);
public sealed record OrderInput(Guid StoreId, string Email, string Fulfillment,
    string PaymentMethod, IReadOnlyList<RequestedItem> Items);
public sealed record CatalogSnapshot(Store? Store, IReadOnlyList<MenuItem> Items,
    IReadOnlyList<Promotion> Promotions);
public sealed class OrderValidationException(string message) : Exception(message);

public sealed class OrderRules(PricingService pricing)
{
    public void Validate(OrderInput input)
    {
        Require(input.StoreId != Guid.Empty, "Не указан магазин.");
        Require(!string.IsNullOrWhiteSpace(input.Email) && input.Email.Length <= 254 &&
            MailAddress.TryCreate(input.Email, out var address) && address.Address == input.Email,
            "Укажите корректный email.");
        Require(input.Fulfillment == "Pickup", "В этом срезе доступен самовывоз (Pickup).");
        Require(input.PaymentMethod == "PayOnReceipt",
            "В этом срезе доступна оплата при получении (PayOnReceipt).");
        Require(input.Items.Count > 0, "Корзина пуста.");
        Require(input.Items.All(item => item.Quantity is >= 1 and <= 99),
            "Количество каждой позиции должно быть от 1 до 99.");
        Require(input.Items.Select(item => item.MenuItemId).Distinct().Count() == input.Items.Count,
            "Объедините повторяющиеся позиции корзины.");
    }

    public Order Create(OrderInput input, CatalogSnapshot catalog, DateTimeOffset now)
    {
        var store = catalog.Store ?? throw new OrderValidationException("Магазин не найден.");
        var localDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now,
            TimeZoneInfo.FindSystemTimeZoneById(store.TimeZoneId)).DateTime);
        var promotions = catalog.Promotions.Where(p =>
            p.StartsOn <= localDate && localDate <= p.EndsOn &&
            p.CountryCode == store.CountryCode &&
            (p.Scope == PromotionScope.National && p.StoreId is null ||
             p.Scope == PromotionScope.Local && p.StoreId == store.Id)).ToList();
        var id = Guid.NewGuid();
        var order = new Order
        {
            Id = id, StoreId = store.Id, Number = $"S-{id:N}", ContactEmail = input.Email,
            Fulfillment = input.Fulfillment, PaymentMethod = input.PaymentMethod,
            Currency = store.Currency, CreatedAtUtc = now.UtcDateTime
        };

        foreach (var requested in input.Items)
        {
            var item = catalog.Items.SingleOrDefault(item => item.Id == requested.MenuItemId &&
                item.StoreId == store.Id && item.Available);
            Require(item is not null, "Позиция недоступна в выбранном магазине.");
            var quote = pricing.Calculate(item!, promotions);
            order.Items.Add(new OrderItem
            {
                Id = Guid.NewGuid(), OrderId = id, MenuItemId = item!.Id,
                NameSnapshot = item.Name, Quantity = requested.Quantity,
                UnitPriceMinor = quote.UnitPriceMinor, PromotionId = quote.PromotionId
            });
        }

        try
        {
            order.TotalMinor = order.Items.Aggregate(0L,
                (total, item) => checked(total + checked(item.UnitPriceMinor * item.Quantity)));
        }
        catch (OverflowException)
        {
            throw new OrderValidationException("Сумма заказа слишком велика.");
        }
        return order;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new OrderValidationException(message);
    }
}
