using CatalogService.Domain;
using Microsoft.EntityFrameworkCore;

namespace CatalogService.Infrastructure;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>().HasData(
            new Product
            {
                Id = 1,
                Name = "Cappuccino",
                Category = "Coffee",
                Price = 1300,
                Stock = 40
            },
            new Product
            {
                Id = 2,
                Name = "Americano",
                Category = "Coffee",
                Price = 1000,
                Stock = 30
            },
            new Product
            {
                Id = 3,
                Name = "Latte",
                Category = "Coffee",
                Price = 1200,
                Stock = 35
            },
            new Product
            {
                Id = 4,
                Name = "Cheesecake",
                Category = "Dessert",
                Price = 1800,
                Stock = 16
            });
    }
}
