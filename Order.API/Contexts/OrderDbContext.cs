using Microsoft.EntityFrameworkCore;

namespace Order.API.Contexts
{
    public class OrderDbContext:DbContext
    {
        public OrderDbContext(DbContextOptions<OrderDbContext> options):base(options) { }

        public DbSet<Models.Entities.Order> Orders { get; set; }
        public DbSet<Models.Entities.OrderItem> OrderItems { get; set; }
    }
}
