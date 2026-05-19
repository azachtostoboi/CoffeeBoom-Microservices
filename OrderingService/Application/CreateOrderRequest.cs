namespace OrderingService.Application;

public class CreateOrderRequest
{
    public string CustomerName { get; set; } = string.Empty;

    public string OrderType { get; set; } = string.Empty;

    public int? TableNumber { get; set; }

    public int UsedBonusPoints { get; set; }

    public List<CreateOrderItemRequest> Items { get; set; } = new();
}

public class CreateOrderItemRequest
{
    public int ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }
}