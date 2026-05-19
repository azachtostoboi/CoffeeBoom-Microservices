using OrderingService.Domain;

namespace OrderingService.Application;

public class OrderCreationResult
{
    public bool IsSuccess { get; set; }

    public string? ErrorMessage { get; set; }

    public Order? Order { get; set; }

    public static OrderCreationResult Success(Order order)
    {
        return new OrderCreationResult
        {
            IsSuccess = true,
            Order = order
        };
    }

    public static OrderCreationResult Failure(string errorMessage)
    {
        return new OrderCreationResult
        {
            IsSuccess = false,
            ErrorMessage = errorMessage
        };
    }
}