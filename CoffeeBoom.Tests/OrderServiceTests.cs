using Microsoft.EntityFrameworkCore;
using Moq;
using OrderingService.Application;
using OrderingService.Domain;
using OrderingService.Events;
using OrderingService.Infrastructure;

namespace CoffeeBoom.Tests;

public class OrderServiceTests
{
    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    private static OrderService CreateOrderService(
        AppDbContext context,
        Mock<IEventPublisher>? eventPublisherMock = null,
        IProductCatalogClient? productCatalogClient = null)
    {
        eventPublisherMock ??= new Mock<IEventPublisher>();
        productCatalogClient ??= new FakeProductCatalogClient();

        eventPublisherMock
            .Setup(p => p.PublishAsync(It.IsAny<OrderCreatedEvent>()))
            .Returns(Task.CompletedTask);

        return new OrderService(context, eventPublisherMock.Object, productCatalogClient);
    }

    [Fact]
    public async Task CreateOrder_TakeawayOrder_ReturnsSuccess()
    {
        var context = CreateDbContext();
        var service = CreateOrderService(context);

        var request = new CreateOrderRequest
        {
            CustomerName = "Mukha",
            OrderType = "Takeaway",
            TableNumber = null,
            UsedBonusPoints = 0,
            Items = new List<CreateOrderItemRequest>
            {
                new CreateOrderItemRequest
                {
                    ProductId = 1,
                    ProductName = "Cappuccino",
                    UnitPrice = 1300,
                    Quantity = 2
                }
            }
        };

        var result = await service.CreateOrderAsync(request);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Order);
        Assert.Equal("Mukha", result.Order.CustomerName);
        Assert.Equal("Takeaway", result.Order.OrderType);
        Assert.Equal(2600, result.Order.TotalAmount);
        Assert.Equal(26, result.Order.EarnedBonusPoints);
        Assert.Single(result.Order.Items);
    }

    [Fact]
    public async Task CreateOrder_WithBonusPoints_AppliesDiscount()
    {
        var context = CreateDbContext();
        var service = CreateOrderService(context);

        var request = new CreateOrderRequest
        {
            CustomerName = "Mukha",
            OrderType = "Takeaway",
            TableNumber = null,
            UsedBonusPoints = 100,
            Items = new List<CreateOrderItemRequest>
            {
                new CreateOrderItemRequest
                {
                    ProductId = 1,
                    ProductName = "Latte",
                    UnitPrice = 1200,
                    Quantity = 2
                }
            }
        };

        var result = await service.CreateOrderAsync(request);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Order);
        Assert.Equal(2300, result.Order.TotalAmount);
        Assert.Equal(23, result.Order.EarnedBonusPoints);
        Assert.Equal(100, result.Order.UsedBonusPoints);
    }

    [Fact]
    public async Task CreateOrder_EmptyItems_ReturnsFailure()
    {
        var context = CreateDbContext();
        var service = CreateOrderService(context);

        var request = new CreateOrderRequest
        {
            CustomerName = "Mukha",
            OrderType = "Takeaway",
            TableNumber = null,
            UsedBonusPoints = 0,
            Items = new List<CreateOrderItemRequest>()
        };

        var result = await service.CreateOrderAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal("Order must contain at least one item.", result.ErrorMessage);
    }

    [Fact]
    public async Task CreateOrder_DineInWithoutTable_ReturnsFailure()
    {
        var context = CreateDbContext();
        var service = CreateOrderService(context);

        var request = new CreateOrderRequest
        {
            CustomerName = "Mukha",
            OrderType = "DineIn",
            TableNumber = null,
            UsedBonusPoints = 0,
            Items = new List<CreateOrderItemRequest>
            {
                new CreateOrderItemRequest
                {
                    ProductId = 1,
                    ProductName = "Americano",
                    UnitPrice = 1000,
                    Quantity = 1
                }
            }
        };

        var result = await service.CreateOrderAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal("TableNumber is required for DineIn orders.", result.ErrorMessage);
    }

    [Fact]
    public async Task CreateOrder_InvalidOrderType_ReturnsFailure()
    {
        var context = CreateDbContext();
        var service = CreateOrderService(context);

        var request = new CreateOrderRequest
        {
            CustomerName = "Mukha",
            OrderType = "Delivery",
            TableNumber = null,
            UsedBonusPoints = 0,
            Items = new List<CreateOrderItemRequest>
            {
                new CreateOrderItemRequest
                {
                    ProductId = 1,
                    ProductName = "Latte",
                    UnitPrice = 1200,
                    Quantity = 1
                }
            }
        };

        var result = await service.CreateOrderAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal("OrderType must be DineIn or Takeaway.", result.ErrorMessage);
    }

    [Fact]
    public async Task CreateOrder_SuccessfulOrder_PublishesEvent()
    {
        var context = CreateDbContext();
        var eventPublisherMock = new Mock<IEventPublisher>();
        var service = CreateOrderService(context, eventPublisherMock);

        var request = new CreateOrderRequest
        {
            CustomerName = "Mukha",
            OrderType = "Takeaway",
            TableNumber = null,
            UsedBonusPoints = 0,
            Items = new List<CreateOrderItemRequest>
            {
                new CreateOrderItemRequest
                {
                    ProductId = 1,
                    ProductName = "Cappuccino",
                    UnitPrice = 1300,
                    Quantity = 2
                }
            }
        };

        var result = await service.CreateOrderAsync(request);

        Assert.True(result.IsSuccess);

        eventPublisherMock.Verify(
            p => p.PublishAsync(It.IsAny<OrderCreatedEvent>()),
            Times.Once);
    }

    [Fact]
    public async Task CreateOrder_ProductDoesNotExist_ReturnsFailureAndDoesNotPersist()
    {
        var context = CreateDbContext();
        var eventPublisherMock = new Mock<IEventPublisher>();
        var productCatalogClient = new FakeProductCatalogClient(
            new Dictionary<int, CatalogProductSnapshot>());
        var service = CreateOrderService(context, eventPublisherMock, productCatalogClient);

        var request = new CreateOrderRequest
        {
            CustomerName = "Mukha",
            OrderType = "Takeaway",
            UsedBonusPoints = 0,
            Items = new List<CreateOrderItemRequest>
            {
                new CreateOrderItemRequest
                {
                    ProductId = 999,
                    ProductName = "Unknown",
                    UnitPrice = 1500,
                    Quantity = 1
                }
            }
        };

        var result = await service.CreateOrderAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal("Product 999 was not found in catalog.", result.ErrorMessage);
        Assert.Empty(context.Orders);
        eventPublisherMock.Verify(
            p => p.PublishAsync(It.IsAny<OrderCreatedEvent>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateOrder_InsufficientStock_ReturnsFailureAndDoesNotPersist()
    {
        var context = CreateDbContext();
        var eventPublisherMock = new Mock<IEventPublisher>();
        var productCatalogClient = new FakeProductCatalogClient(
            new Dictionary<int, CatalogProductSnapshot>
            {
                [1] = new CatalogProductSnapshot(1, "Cappuccino", "Coffee", 1300, 1)
            });
        var service = CreateOrderService(context, eventPublisherMock, productCatalogClient);

        var request = new CreateOrderRequest
        {
            CustomerName = "Mukha",
            OrderType = "Takeaway",
            UsedBonusPoints = 0,
            Items = new List<CreateOrderItemRequest>
            {
                new CreateOrderItemRequest
                {
                    ProductId = 1,
                    ProductName = "Cappuccino",
                    UnitPrice = 1300,
                    Quantity = 2
                }
            }
        };

        var result = await service.CreateOrderAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal("Product Cappuccino has only 1 item(s) in stock.", result.ErrorMessage);
        Assert.Empty(context.Orders);
        eventPublisherMock.Verify(
            p => p.PublishAsync(It.IsAny<OrderCreatedEvent>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateOrder_NonPositiveQuantity_ReturnsFailure()
    {
        var context = CreateDbContext();
        var service = CreateOrderService(context);

        var request = new CreateOrderRequest
        {
            CustomerName = "Mukha",
            OrderType = "Takeaway",
            UsedBonusPoints = 0,
            Items = new List<CreateOrderItemRequest>
            {
                new CreateOrderItemRequest
                {
                    ProductId = 1,
                    ProductName = "Cappuccino",
                    UnitPrice = 1300,
                    Quantity = 0
                }
            }
        };

        var result = await service.CreateOrderAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal("Item quantity must be greater than zero.", result.ErrorMessage);
    }

    private sealed class FakeProductCatalogClient : IProductCatalogClient
    {
        private readonly IReadOnlyDictionary<int, CatalogProductSnapshot> _products;

        public FakeProductCatalogClient()
            : this(new Dictionary<int, CatalogProductSnapshot>
            {
                [1] = new CatalogProductSnapshot(1, "Cappuccino", "Coffee", 1300, 100),
                [2] = new CatalogProductSnapshot(2, "Americano", "Coffee", 1000, 100),
                [3] = new CatalogProductSnapshot(3, "Latte", "Coffee", 1200, 100)
            })
        {
        }

        public FakeProductCatalogClient(IReadOnlyDictionary<int, CatalogProductSnapshot> products)
        {
            _products = products;
        }

        public Task<CatalogProductSnapshot?> GetProductAsync(int productId, CancellationToken cancellationToken = default)
        {
            _products.TryGetValue(productId, out var product);
            return Task.FromResult(product);
        }
    }
}
