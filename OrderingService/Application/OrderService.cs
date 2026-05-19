using OrderingService.Domain;
using OrderingService.Events;
using OrderingService.Infrastructure;

namespace OrderingService.Application;

public class OrderService : IOrderService
{
    private readonly AppDbContext _context;
    private readonly IEventPublisher _eventPublisher;
    private readonly IProductCatalogClient _productCatalogClient;

    public OrderService(
        AppDbContext context,
        IEventPublisher eventPublisher,
        IProductCatalogClient productCatalogClient)
    {
        _context = context;
        _eventPublisher = eventPublisher;
        _productCatalogClient = productCatalogClient;
    }

    public async Task<OrderCreationResult> CreateOrderAsync(CreateOrderRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.CustomerName))
        {
            return OrderCreationResult.Failure("CustomerName is required.");
        }

        if (request.Items.Count == 0)
        {
            return OrderCreationResult.Failure("Order must contain at least one item.");
        }

        if (request.OrderType != "DineIn" && request.OrderType != "Takeaway")
        {
            return OrderCreationResult.Failure("OrderType must be DineIn or Takeaway.");
        }

        if (request.OrderType == "DineIn" && request.TableNumber == null)
        {
            return OrderCreationResult.Failure("TableNumber is required for DineIn orders.");
        }

        if (request.UsedBonusPoints < 0)
        {
            return OrderCreationResult.Failure("UsedBonusPoints cannot be negative.");
        }

        foreach (var item in request.Items)
        {
            if (item.Quantity <= 0)
            {
                return OrderCreationResult.Failure("Item quantity must be greater than zero.");
            }

            if (item.UnitPrice <= 0)
            {
                return OrderCreationResult.Failure("Item unit price must be greater than zero.");
            }

            var product = await _productCatalogClient.GetProductAsync(item.ProductId);

            if (product == null)
            {
                return OrderCreationResult.Failure($"Product {item.ProductId} was not found in catalog.");
            }

            if (product.Stock < item.Quantity)
            {
                return OrderCreationResult.Failure(
                    $"Product {product.Name} has only {product.Stock} item(s) in stock.");
            }
        }

        var totalBeforeBonus = request.Items.Sum(i => i.UnitPrice * i.Quantity);

        var discount = request.UsedBonusPoints;

        if (discount > totalBeforeBonus)
        {
            discount = (int)totalBeforeBonus;
        }

        var finalTotal = totalBeforeBonus - discount;

        var earnedBonusPoints = (int)(finalTotal / 100);

        var order = new Order
        {
            CustomerName = request.CustomerName,
            OrderType = request.OrderType,
            TableNumber = request.TableNumber,
            UsedBonusPoints = request.UsedBonusPoints,
            TotalAmount = finalTotal,
            EarnedBonusPoints = earnedBonusPoints,
            Items = request.Items.Select(i => new OrderItem
            {
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                UnitPrice = i.UnitPrice,
                Quantity = i.Quantity
            }).ToList()
        };

        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        var orderCreatedEvent = new OrderCreatedEvent
        {
            OrderId = order.Id,
            CustomerName = order.CustomerName,
            OrderType = order.OrderType,
            TotalAmount = order.TotalAmount,
            CreatedAt = order.CreatedAt,
            Items = order.Items.Select(i => new OrderCreatedItemEvent
            {
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                Quantity = i.Quantity
            }).ToList()
        };

        await _eventPublisher.PublishAsync(orderCreatedEvent);

        return OrderCreationResult.Success(order);
    }
}
