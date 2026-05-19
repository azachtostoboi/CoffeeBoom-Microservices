namespace OrderingService.Domain;

public class Order
{
    public int Id { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public string OrderType { get; set; } = string.Empty; 
    // DineIn или Takeaway

    public int? TableNumber { get; set; }

    public decimal TotalAmount { get; set; }

    public int UsedBonusPoints { get; set; }

    public int EarnedBonusPoints { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<OrderItem> Items { get; set; } = new();
}