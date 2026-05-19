using CatalogService.Events;

namespace CatalogService.Application;

public interface IStockService
{
    Task<StockUpdateResult> ApplyOrderAsync(
        OrderCreatedEvent orderCreatedEvent,
        CancellationToken cancellationToken = default);
}
