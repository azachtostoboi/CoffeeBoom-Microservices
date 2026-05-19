using CatalogService.Events;
using CatalogService.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CatalogService.Application;

public sealed class StockService : IStockService
{
    private readonly AppDbContext _context;

    public StockService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<StockUpdateResult> ApplyOrderAsync(
        OrderCreatedEvent orderCreatedEvent,
        CancellationToken cancellationToken = default)
    {
        if (orderCreatedEvent.Items.Count == 0)
        {
            return StockUpdateResult.Failure("OrderCreatedEvent must contain at least one item.");
        }

        var requestedQuantities = orderCreatedEvent.Items
            .GroupBy(i => i.ProductId)
            .ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));

        if (requestedQuantities.Any(pair => pair.Value <= 0))
        {
            return StockUpdateResult.Failure("Item quantity must be greater than zero.");
        }

        var productIds = requestedQuantities.Keys.ToList();
        var products = await _context.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        foreach (var (productId, quantity) in requestedQuantities)
        {
            if (!products.TryGetValue(productId, out var product))
            {
                return StockUpdateResult.Failure($"Product {productId} was not found in catalog.");
            }

            if (product.Stock < quantity)
            {
                return StockUpdateResult.Failure(
                    $"Product {product.Name} has only {product.Stock} item(s) in stock.");
            }
        }

        foreach (var (productId, quantity) in requestedQuantities)
        {
            products[productId].Stock -= quantity;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return StockUpdateResult.Success();
    }
}
