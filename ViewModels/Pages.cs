using TechZone.Models;
using System.ComponentModel.DataAnnotations;
namespace TechZone.ViewModels;

public record Gallery(List<Product> Results, List<Category> Categories, int Count, List<Product> Recommendations, Product? Feature);
public class Credentials
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, MinLength(8), MaxLength(128)] public string Password { get; set; } = "";
    [StringLength(80)] public string? FullName { get; set; }
}
public record Basket(List<CartItem> Items, int? Buy = null, string? Token = null)
{
    // One pricing instant per quote, including the instant a discount expires.
    private readonly DateTime quotedAt = DateTime.Now;
    public decimal Unit(CartItem item) => item.Product.PriceAt(quotedAt);
    public decimal Total => Items.Sum(i => i.Quantity * Unit(i));
    public string Snapshot => string.Join("|", Items.OrderBy(x => x.ProductId).Select(x => $"{x.ProductId}/{x.Quantity}/{x.Product.Price}/{Unit(x)}"));
}
public record Dashboard(List<Product> Products, List<Category> Categories, List<Shopper> Customers, List<Order> Orders);
