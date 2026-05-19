using System.Text.Json;
using CatalogService.Domain;
using CatalogService.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;

namespace CatalogService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductController : ControllerBase
{
    private const string ProductsCacheKey = "catalog:products";

    private readonly AppDbContext _context;
    private readonly IDatabase _cache;

    public ProductController(AppDbContext context, IConnectionMultiplexer redis)
    {
        _context = context;
        _cache = redis.GetDatabase();
    }

    /// <summary>
    /// Gets products with optional advanced filtering.
    /// </summary>
    /// <param name="search">Search by product name or category.</param>
    /// <param name="category">Filter by category.</param>
    /// <param name="minPrice">Minimum product price.</param>
    /// <param name="maxPrice">Maximum product price.</param>
    /// <param name="onlyInStock">If true, returns only products with stock greater than zero.</param>
    /// <param name="sortBy">Sort field: name, price, stock.</param>
    /// <param name="descending">Sort direction.</param>
    /// <returns>Filtered list of products.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(List<Product>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search,
        [FromQuery] string? category,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] bool? onlyInStock,
        [FromQuery] string? sortBy,
        [FromQuery] bool descending = false)
    {
        var hasFilters =
            !string.IsNullOrWhiteSpace(search) ||
            !string.IsNullOrWhiteSpace(category) ||
            minPrice.HasValue ||
            maxPrice.HasValue ||
            onlyInStock.HasValue ||
            !string.IsNullOrWhiteSpace(sortBy) ||
            descending;

        if (!hasFilters)
        {
            var cachedProducts = await _cache.StringGetAsync(ProductsCacheKey);

            if (!cachedProducts.IsNullOrEmpty)
            {
                var productsFromCache = JsonSerializer.Deserialize<List<Product>>(cachedProducts.ToString());
                return Ok(productsFromCache);
            }
        }

        var query = _context.Products.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = search.ToLower();

            query = query.Where(p =>
                p.Name.ToLower().Contains(normalizedSearch) ||
                p.Category.ToLower().Contains(normalizedSearch));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            var normalizedCategory = category.ToLower();

            query = query.Where(p =>
                p.Category.ToLower() == normalizedCategory);
        }

        if (minPrice.HasValue)
        {
            query = query.Where(p => p.Price >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            query = query.Where(p => p.Price <= maxPrice.Value);
        }

        if (onlyInStock == true)
        {
            query = query.Where(p => p.Stock > 0);
        }

        query = sortBy?.ToLower() switch
        {
            "name" => descending
                ? query.OrderByDescending(p => p.Name)
                : query.OrderBy(p => p.Name),

            "price" => descending
                ? query.OrderByDescending(p => p.Price)
                : query.OrderBy(p => p.Price),

            "stock" => descending
                ? query.OrderByDescending(p => p.Stock)
                : query.OrderBy(p => p.Stock),

            _ => query.OrderBy(p => p.Id)
        };

        var products = await query.ToListAsync();

        if (!hasFilters)
        {
            var serializedProducts = JsonSerializer.Serialize(products);

            await _cache.StringSetAsync(
                ProductsCacheKey,
                serializedProducts,
                TimeSpan.FromMinutes(5));
        }

        return Ok(products);
    }

    /// <summary>
    /// Gets one product by id.
    /// </summary>
    /// <param name="id">Product id.</param>
    /// <returns>Product by id.</returns>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(Product), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var product = await _context.Products.FindAsync(id);

        if (product == null)
        {
            return NotFound();
        }

        return Ok(product);
    }

    /// <summary>
    /// Creates a new product.
    /// </summary>
    /// <param name="product">Product data.</param>
    /// <returns>Created product.</returns>
    [HttpPost]
    [ProducesResponseType(typeof(Product), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(Product product)
    {
        if (string.IsNullOrWhiteSpace(product.Name))
        {
            return BadRequest("Product name is required.");
        }

        if (string.IsNullOrWhiteSpace(product.Category))
        {
            return BadRequest("Product category is required.");
        }

        if (product.Price <= 0)
        {
            return BadRequest("Product price must be greater than zero.");
        }

        if (product.Stock < 0)
        {
            return BadRequest("Product stock cannot be negative.");
        }

        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        await _cache.KeyDeleteAsync(ProductsCacheKey);

        return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
    }

    /// <summary>
    /// Updates an existing product.
    /// </summary>
    /// <param name="id">Product id.</param>
    /// <param name="updatedProduct">Updated product data.</param>
    /// <returns>No content if update is successful.</returns>
    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, Product updatedProduct)
    {
        var product = await _context.Products.FindAsync(id);

        if (product == null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(updatedProduct.Name))
        {
            return BadRequest("Product name is required.");
        }

        if (string.IsNullOrWhiteSpace(updatedProduct.Category))
        {
            return BadRequest("Product category is required.");
        }

        if (updatedProduct.Price <= 0)
        {
            return BadRequest("Product price must be greater than zero.");
        }

        if (updatedProduct.Stock < 0)
        {
            return BadRequest("Product stock cannot be negative.");
        }

        product.Name = updatedProduct.Name;
        product.Category = updatedProduct.Category;
        product.Price = updatedProduct.Price;
        product.Stock = updatedProduct.Stock;

        await _context.SaveChangesAsync();

        await _cache.KeyDeleteAsync(ProductsCacheKey);

        return NoContent();
    }

    /// <summary>
    /// Deletes product by id.
    /// </summary>
    /// <param name="id">Product id.</param>
    /// <returns>No content if delete is successful.</returns>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _context.Products.FindAsync(id);

        if (product == null)
        {
            return NotFound();
        }

        _context.Products.Remove(product);
        await _context.SaveChangesAsync();

        await _cache.KeyDeleteAsync(ProductsCacheKey);

        return NoContent();
    }
}