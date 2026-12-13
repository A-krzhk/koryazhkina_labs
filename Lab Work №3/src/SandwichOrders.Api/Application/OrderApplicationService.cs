using SandwichOrders.Api.Domain;

namespace SandwichOrders.Api.Application;

public sealed record CreateOrderResult(Guid Id, string Number, string Status,
    long TotalMinor, string Currency, string PaymentMethod);

public sealed class OrderApplicationService(ICatalogReader catalog, IOrderWriter orders,
    OrderRules rules, TimeProvider clock)
{
    public async Task<CreateOrderResult> CreateAsync(OrderInput input, CancellationToken cancellationToken)
    {
        rules.Validate(input);
        var snapshot = await catalog.LoadAsync(input.StoreId,
            input.Items.Select(item => item.MenuItemId).ToArray(), cancellationToken);
        var order = rules.Create(input, snapshot, clock.GetUtcNow());
        await orders.SaveAsync(order, cancellationToken);
        return new CreateOrderResult(order.Id, order.Number, order.Status,
            order.TotalMinor, order.Currency, order.PaymentMethod);
    }
}
