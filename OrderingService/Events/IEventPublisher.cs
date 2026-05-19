namespace OrderingService.Events;

public interface IEventPublisher
{
    Task PublishAsync(OrderCreatedEvent orderCreatedEvent);
}