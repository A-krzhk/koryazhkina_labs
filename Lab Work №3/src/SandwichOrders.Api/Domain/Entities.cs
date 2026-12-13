namespace SandwichOrders.Api.Domain;

public enum PromotionScope { National, Local }

public sealed class Store
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string CountryCode { get; set; } = "";
    public string Currency { get; set; } = "";
    public string TimeZoneId { get; set; } = "UTC";
}

public sealed class MenuItem
{
    public Guid Id { get; set; }
    public Guid StoreId { get; set; }
    public string Name { get; set; } = "";
    public long PriceMinor { get; set; }
    public bool Available { get; set; }
}

public sealed class Promotion
{
    public Guid Id { get; set; }
    public Guid? StoreId { get; set; }
    public string CountryCode { get; set; } = "";
    public PromotionScope Scope { get; set; }
    public string Title { get; set; } = "";
    public int DiscountPercent { get; set; }
    public DateOnly StartsOn { get; set; }
    public DateOnly EndsOn { get; set; }
    public List<PromotionMenuItem> MenuItems { get; set; } = [];
}

public sealed class PromotionMenuItem
{
    public Guid PromotionId { get; set; }
    public Guid MenuItemId { get; set; }
}

public sealed class Order
{
    public Guid Id { get; set; }
    public Guid StoreId { get; set; }
    public string Number { get; set; } = "";
    public string ContactEmail { get; set; } = "";
    public string Fulfillment { get; set; } = "Pickup";
    public string PaymentMethod { get; set; } = "PayOnReceipt";
    public string Status { get; set; } = "Created";
    public long TotalMinor { get; set; }
    public string Currency { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public List<OrderItem> Items { get; set; } = [];
}

public sealed class OrderItem
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public Guid MenuItemId { get; set; }
    public Guid? PromotionId { get; set; }
    public string NameSnapshot { get; set; } = "";
    public long UnitPriceMinor { get; set; }
    public int Quantity { get; set; }
}
