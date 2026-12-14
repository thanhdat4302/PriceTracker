using Microsoft.EntityFrameworkCore;

namespace PriceTracker.Models
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Product> Products { get; set; }
        public DbSet<ProductLink> ProductLinks { get; set; }
        public DbSet<PriceHistory> PriceHistories { get; set; }
    }
}