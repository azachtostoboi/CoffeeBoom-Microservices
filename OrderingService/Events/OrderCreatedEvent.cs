namespace OrderingService.Events;

public class OrderCreatedEvent
{
    public int OrderId { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public string OrderType { get; set; } = string.Empty;

    public decimal TotalAmount { get; set; }

    public DateTime CreatedAt { get; set; }

    public List<OrderCreatedItemEvent> Items { get; set; } = new();
}

public class OrderCreatedItemEvent
{
    public int ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public int Quantity { get; set; }
}