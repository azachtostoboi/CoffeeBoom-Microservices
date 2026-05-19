using System.Text;
using System.Text.Json;
using CatalogService.Application;
using CatalogService.Infrastructure;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using StackExchange.Redis;

namespace CatalogService.Events;

public class RabbitMqOrderConsumer : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;

    public RabbitMqOrderConsumer(IServiceScopeFactory scopeFactory, IConfiguration configuration)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await StartConsumerAsync(stoppingToken);

                while (!stoppingToken.IsCancellationRequested)
                {
                    await Task.Delay(1000, stoppingToken);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"RabbitMQ is not ready yet. Retrying in 5 seconds. Error: {ex.Message}");

                try
                {
                    await Task.Delay(5000, stoppingToken);
                }
                catch (TaskCanceledException)
                {
                    return;
                }
            }
        }
    }

    private async Task StartConsumerAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _configuration["RabbitMq:Host"] ?? "localhost",
            UserName = _configuration["RabbitMq:User"] ?? "guest",
            Password = _configuration["RabbitMq:Password"] ?? "guest"
        };

        var connection = await factory.CreateConnectionAsync(stoppingToken);
        var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.ExchangeDeclareAsync(
            exchange: "orders.exchange",
            type: ExchangeType.Fanout,
            durable: true,
            cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: "catalog.order-created.queue",
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: stoppingToken);

        await channel.QueueBindAsync(
            queue: "catalog.order-created.queue",
            exchange: "orders.exchange",
            routingKey: string.Empty,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            try
            {
                var json = Encoding.UTF8.GetString(eventArgs.Body.ToArray());
                var orderCreatedEvent = JsonSerializer.Deserialize<OrderCreatedEvent>(json);

                if (orderCreatedEvent == null)
                {
                    await channel.BasicAckAsync(eventArgs.DeliveryTag, false, stoppingToken);
                    return;
                }

                using var scope = _scopeFactory.CreateScope();

                var stockService = scope.ServiceProvider.GetRequiredService<IStockService>();
                var redis = scope.ServiceProvider.GetRequiredService<IConnectionMultiplexer>();
                var cache = redis.GetDatabase();

                var result = await stockService.ApplyOrderAsync(orderCreatedEvent, stoppingToken);

                if (!result.IsSuccess)
                {
                    Console.WriteLine(
                        $"Catalog stock update skipped for OrderCreatedEvent #{orderCreatedEvent.OrderId}: {result.ErrorMessage}");
                    await channel.BasicAckAsync(eventArgs.DeliveryTag, false, stoppingToken);
                    return;
                }

                await cache.KeyDeleteAsync("catalog:products");

                Console.WriteLine($"Catalog stock updated for OrderCreatedEvent #{orderCreatedEvent.OrderId}");

                await channel.BasicAckAsync(eventArgs.DeliveryTag, false, stoppingToken);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"RabbitMQ consumer error: {ex.Message}");
                await channel.BasicNackAsync(eventArgs.DeliveryTag, false, true, stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(
            queue: "catalog.order-created.queue",
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        Console.WriteLine("CatalogService RabbitMQ consumer started.");
    }
}
