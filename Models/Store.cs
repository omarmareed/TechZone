using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
namespace TechZone.Models;

public class Shopper : IdentityUser
{
    public string FullName { get; set; } = "";
}
public class Category
{
    public int Id { get; set; }
    [Required, StringLength(45, MinimumLength = 2)] public string Name { get; set; } = "";
}
public class Product
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [Required, StringLength(800)] public string Description { get; set; } = "";
    [Required, StringLength(800)] public string Specifications { get; set; } = "";
    [Required, RegularExpression(@"^(/images/[\w.-]+|https://[^\s]+)$", ErrorMessage = "Use /images/filename.webp or an HTTPS image URL.")]
    public string ImageUrl { get; set; } = "";
    public int CategoryId { get; set; }
    public Category? Category { get; set; }
    [Range(typeof(decimal), "0.01", "999999.99")] public decimal Price { get; set; }
    [Range(0, 1000000)] public int Stock { get; set; }
    public bool IsHidden { get; set; }
    public bool IsDeleted { get; set; }
    [Range(0, 99)] public int Discount { get; set; }
    public DateTime? Starts { get; set; }
    public DateTime? Ends { get; set; }
    public bool IsActive(DateTime at) => Discount > 0 && Starts <= at && Ends > at;
    public bool OnSale => IsActive(DateTime.Now);
    public decimal Current => PriceAt(DateTime.Now);
    public decimal PriceAt(DateTime at) => IsActive(at) ? Math.Round(Price * (100 - Discount) / 100, 2, MidpointRounding.AwayFromZero) : Price;
    public bool Available => !IsHidden && !IsDeleted && Stock > 0;
}
public class Cart
{
    public int Id { get; set; }
    public string ShopperId { get; set; } = "";
    public Shopper Shopper { get; set; } = null!;
    public List<CartItem> Items { get; set; } = new();
}
public class CartItem
{
    public int Id { get; set; }
    public int CartId { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int Quantity { get; set; }
}
public enum Stage { Pending, Processing, Shipped, Delivered, Cancelled }
public class Order
{
    public int Id { get; set; }
    public string ShopperId { get; set; } = "";
    public Shopper Shopper { get; set; } = null!;
    public DateTime Created { get; set; } = DateTime.Now;
    public Stage Status { get; set; }
    public Guid CheckoutId { get; set; }
    public decimal Total { get; set; }
    public bool Paid { get; set; }
    public List<OrderItem> Items { get; set; } = new();
}
public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public string Name { get; set; } = "";
    public int Quantity { get; set; }
    public decimal Original { get; set; }
    public decimal UnitPrice { get; set; }
}
