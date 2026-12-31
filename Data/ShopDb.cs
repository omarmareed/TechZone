using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TechZone.Models;
namespace TechZone.Data;

public class ShopDb(DbContextOptions<ShopDb> options) : IdentityDbContext<Shopper>(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> Lines => Set<OrderItem>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Notice> Notices => Set<Notice>();
    public DbSet<Exchange> Exchanges => Set<Exchange>();
    public IQueryable<Order> Purchases(string uid) => Orders.Where(o => o.ShopperId == uid && o.Paid && o.Status != Stage.Cancelled);
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> Items => Set<CartItem>();
    public IQueryable<Product> Catalog => Products.Include(x => x.Category).Where(x => !x.IsHidden && !x.IsDeleted);
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<Review>().HasIndex(r => new { r.Owner, r.ProductId }).IsUnique();
        b.Entity<Order>().Property(o => o.Status).IsConcurrencyToken();
        b.Entity<Category>().HasIndex(x => x.Name).IsUnique();
        b.Entity<Order>().HasIndex(x => x.CheckoutId).IsUnique();
        b.Entity<Cart>().HasIndex(x => x.ShopperId).IsUnique();
        b.Entity<CartItem>().HasIndex(x => new { x.CartId, x.ProductId }).IsUnique();
        b.Entity<Product>().Property(x => x.Stock).IsConcurrencyToken();
        b.Entity<Product>().Property(x => x.IsDeleted).IsConcurrencyToken();
        b.Entity<Product>().ToTable(t => t.HasCheckConstraint("PositiveStock", "Stock >= 0"));
    }
}
