namespace OrderingService.Application;

public interface IOrderService
{
    Task<OrderCreationResult> CreateOrderAsync(CreateOrderRequest request);
}