namespace OrderingService.Application;

public interface IProductCatalogClient
{
    Task<CatalogProductSnapshot?> GetProductAsync(
        int productId,
        CancellationToken cancellationToken = default);
}
