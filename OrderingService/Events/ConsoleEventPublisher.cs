using System.Text.Json;

namespace OrderingService.Events;

public class ConsoleEventPublisher : IEventPublisher
{
    public Task PublishAsync(OrderCreatedEvent orderCreatedEvent)
    {
        var json = JsonSerializer.Serialize(orderCreatedEvent);
        Console.WriteLine($"OrderCreatedEvent published: {json}");

        return Task.CompletedTask;
    }
}