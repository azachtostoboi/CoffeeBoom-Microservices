using CatalogService.Application;
using CatalogService.Domain;
using CatalogService.Events;
using CatalogService.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBoom.Tests;

public class StockServiceTests
{
    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public async Task ApplyOrder_DecreasesProductStock()
    {
        var context = CreateDbContext();
        context.Products.Add(new Product
        {
            Id = 1,
            Name = "Cappuccino",
            Category = "Coffee",
            Price = 1300,
            Stock = 10
        });
        await context.SaveChangesAsync();

        var service = new StockService(context);

        var result = await service.ApplyOrderAsync(new OrderCreatedEvent
        {
            OrderId = 1,
            Items = new List<OrderCreatedItemEvent>
            {
                new OrderCreatedItemEvent
                {
                    ProductId = 1,
                    ProductName = "Cappuccino",
                    Quantity = 3
                }
            }
        });

        Assert.True(result.IsSuccess);
        Assert.Equal(7, (await context.Products.SingleAsync()).Stock);
    }

    [Fact]
    public async Task ApplyOrder_InsufficientStock_ReturnsFailureWithoutChangingStock()
    {
        var context = CreateDbContext();
        context.Products.Add(new Product
        {
            Id = 1,
            Name = "Cappuccino",
            Category = "Coffee",
            Price = 1300,
            Stock = 1
        });
        await context.SaveChangesAsync();

        var service = new StockService(context);

        var result = await service.ApplyOrderAsync(new OrderCreatedEvent
        {
            OrderId = 1,
            Items = new List<OrderCreatedItemEvent>
            {
                new OrderCreatedItemEvent
                {
                    ProductId = 1,
                    ProductName = "Cappuccino",
                    Quantity = 2
                }
            }
        });

        Assert.False(result.IsSuccess);
        Assert.Equal("Product Cappuccino has only 1 item(s) in stock.", result.ErrorMessage);
        Assert.Equal(1, (await context.Products.SingleAsync()).Stock);
    }

    [Fact]
    public async Task ApplyOrder_MissingProduct_ReturnsFailure()
    {
        var context = CreateDbContext();
        var service = new StockService(context);

        var result = await service.ApplyOrderAsync(new OrderCreatedEvent
        {
            OrderId = 1,
            Items = new List<OrderCreatedItemEvent>
            {
                new OrderCreatedItemEvent
                {
                    ProductId = 99,
                    ProductName = "Unknown",
                    Quantity = 1
                }
            }
        });

        Assert.False(result.IsSuccess);
        Assert.Equal("Product 99 was not found in catalog.", result.ErrorMessage);
    }
}
