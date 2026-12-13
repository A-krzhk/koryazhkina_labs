using Microsoft.EntityFrameworkCore;
using SandwichOrders.Api.Application;
using SandwichOrders.Api.Domain;

namespace SandwichOrders.Api.Infrastructure;

public sealed class EfOrderRepository(OrdersDbContext db) : ICatalogReader, IOrderWriter
{
    public async Task<CatalogSnapshot> LoadAsync(Guid storeId, IReadOnlyCollection<Guid> itemIds,
        CancellationToken cancellationToken)
    {
        var store = await db.Stores.AsNoTracking().SingleOrDefaultAsync(x => x.Id == storeId, cancellationToken);
        if (store is null) return new CatalogSnapshot(null, [], []);
        var items = await db.MenuItems.AsNoTracking()
            .Where(x => x.StoreId == storeId && itemIds.Contains(x.Id)).ToListAsync(cancellationToken);
        var promotions = await db.Promotions.AsNoTracking().Include(x => x.MenuItems)
            .Where(x => x.CountryCode == store.CountryCode && (x.StoreId == null || x.StoreId == storeId))
            .ToListAsync(cancellationToken);
        return new CatalogSnapshot(store, items, promotions);
    }

    public async Task SaveAsync(Order order, CancellationToken cancellationToken)
    {
        db.Orders.Add(order);
        // EF Core saves the order and all its lines in one database transaction.
        await db.SaveChangesAsync(cancellationToken);
    }
}
