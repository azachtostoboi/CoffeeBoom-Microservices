using System.Net;
using System.Net.Http.Json;
using OrderingService.Application;

namespace OrderingService.Infrastructure;

public sealed class ProductCatalogClient : IProductCatalogClient
{
    private readonly HttpClient _httpClient;

    public ProductCatalogClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<CatalogProductSnapshot?> GetProductAsync(
        int productId,
        CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetAsync($"/api/Product/{productId}", cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<CatalogProductSnapshot>(
            cancellationToken: cancellationToken);
    }
}
