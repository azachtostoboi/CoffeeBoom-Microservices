namespace CatalogService.Application;

public sealed class StockUpdateResult
{
    private StockUpdateResult(bool isSuccess, string? errorMessage)
    {
        IsSuccess = isSuccess;
        ErrorMessage = errorMessage;
    }

    public bool IsSuccess { get; }

    public string? ErrorMessage { get; }

    public static StockUpdateResult Success()
    {
        return new StockUpdateResult(true, null);
    }

    public static StockUpdateResult Failure(string errorMessage)
    {
        return new StockUpdateResult(false, errorMessage);
    }
}
