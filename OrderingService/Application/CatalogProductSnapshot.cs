namespace OrderingService.Application;

public sealed record CatalogProductSnapshot(
    int Id,
    string Name,
    string Category,
    decimal Price,
    int Stock);
