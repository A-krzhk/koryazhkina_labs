using SandwichOrders.Api.Domain;

namespace SandwichOrders.Api.Application;

public interface ICatalogReader
{
    Task<CatalogSnapshot> LoadAsync(Guid storeId, IReadOnlyCollection<Guid> itemIds,
        CancellationToken cancellationToken);
}

public interface IOrderWriter
{
    Task SaveAsync(Order order, CancellationToken cancellationToken);
}
