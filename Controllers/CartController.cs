using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechZone.Data;
using TechZone.Models;
using TechZone.ViewModels;
namespace TechZone.Controllers;

[Authorize(Roles = "Customer")]
public class CartController(ShopDb db, IDataProtectionProvider protection, TechZone.Services.Notifications mail) : Controller
{
    string Uid => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    readonly IDataProtector protector = protection.CreateProtector("TechZone.Checkout.v1");
    record Ticket(Guid Id, string Owner, int? Buy, int Quantity, string Snapshot, DateTime Expires);
    Cart? Load() => db.Carts.Include(c => c.Items).ThenInclude(i => i.Product).SingleOrDefault(c => c.ShopperId == Uid);
    IActionResult Error(string reason, string path = "/Cart")
    {
        TempData["Error"] = reason;
        return Redirect(path);
    }
    public IActionResult Index() => View("Basket", new Basket(Load()?.Items ?? new()));
    [HttpPost]
    public IActionResult Add(int id, int quantity = 1)
    {
        using var tx = db.Database.BeginTransaction();
        var p = db.Catalog.SingleOrDefault(p => p.Id == id);
        if (p == null || !p.Available) return Error("Product is no longer available.");
        var cart = Load();
        if (cart == null) { cart = new Cart { ShopperId = Uid }; db.Carts.Add(cart); }
        var item = cart.Items.FirstOrDefault(i => i.ProductId == id);
        if (!ModelState.IsValid || quantity < 1 || quantity > p.Stock - (item?.Quantity ?? 0)) return Error($"Only {p.Stock} in stock. Check the quantity already in your bag.");
        if (item == null) cart.Items.Add(new CartItem { Product = p, Quantity = quantity });
        else item.Quantity += quantity;
        db.SaveChanges(); tx.Commit();
        TempData["Success"] = p.Name + " added to your bag.";
        return Redirect("/Cart");
    }
    [HttpPost]
    public IActionResult Change(int id, int quantity, bool remove = false)
    {
        using var tx = db.Database.BeginTransaction();
        var item = Load()?.Items.SingleOrDefault(i => i.Id == id);
        if (item == null) return Error("This item is not in your bag.");
        if (remove) db.Items.Remove(item);
        else if (!ModelState.IsValid || quantity < 1 || !item.Product.Available || quantity > item.Product.Stock)
            return Error($"Choose an available quantity. Current stock: {(item.Product.Available ? item.Product.Stock : 0)}.");
        else item.Quantity = quantity;
        db.SaveChanges();
        tx.Commit();
        return Redirect("/Cart");
    }
    Basket Review(int? buy, int quantity)
    {
        if (buy == null) return new Basket(Load()?.Items ?? new());
        var product = db.Catalog.FirstOrDefault(p => p.Id == buy);
        return new Basket(product == null ? new() : new() { new CartItem { Product = product, ProductId = product.Id, Quantity = quantity } }, buy);
    }
    static string? Check(Basket basket)
    {
        if (basket.Items.Count == 0) return "No items are available for checkout.";
        foreach (var i in basket.Items)
        {
            if (!i.Product.Available) return i.Product.Name + " is unavailable.";
            if (i.Quantity < 1 || i.Quantity > i.Product.Stock) return $"Only {i.Product.Stock} units of {i.Product.Name} remain.";
        }
        return null;
    }
    [HttpGet, RequireHttps]
    public IActionResult Checkout(int? buy, int quantity = 1)
    {
        if (!ModelState.IsValid) return Error("Invalid product.");
        var basket = Review(buy, quantity);
        if (Check(basket) is string reason) return Error(reason);
        var ticket = new Ticket(Guid.NewGuid(), Uid, buy, quantity, basket.Snapshot, DateTime.UtcNow.AddMinutes(20));
        return View("Basket", basket with { Token = protector.Protect(JsonSerializer.Serialize(ticket)) });
    }
    [HttpPost, RequireHttps]
    public IActionResult Pay(string? token, string? outcome)
    {
        Ticket? ticket;
        try { ticket = JsonSerializer.Deserialize<Ticket>(protector.Unprotect(token ?? "")); }
        catch (System.Security.Cryptography.CryptographicException) { return Error("Invalid confirmation. Start checkout again."); }
        if (ticket == null || ticket.Owner != Uid || ticket.Expires < DateTime.UtcNow) return Error("Checkout expired. Review your order again.");
        // SQLite starts a non-deferred write transaction. A retry sees the committed order.
        using var tx = db.Database.BeginTransaction();
        var previous = db.Orders.SingleOrDefault(o => o.CheckoutId == ticket.Id);
        if (previous != null) return RedirectToAction(nameof(Orders), new { id = previous.Id });
        var basket = Review(ticket.Buy, ticket.Quantity);
        if (Check(basket) is string reason) return Error(reason);
        if (ticket.Snapshot != basket.Snapshot) return Error("Prices or quantities changed. Please review the new total.");
        if (outcome != "success") return Error(outcome == "fail" ? "Simulated payment declined. No stock was deducted." : "Choose a payment outcome.", Url.Action(nameof(Checkout), new { buy = ticket.Buy, quantity = ticket.Quantity })!);
        var order = new Order { ShopperId = Uid, CheckoutId = ticket.Id, Paid = true };
        foreach (var item in basket.Items)
        {
            var p = item.Product;
            var changed = db.Products.Where(x => x.Id == p.Id && !x.IsDeleted && !x.IsHidden && x.Stock >= item.Quantity)
                .ExecuteUpdate(s => s.SetProperty(x => x.Stock, x => x.Stock - item.Quantity));
            if (changed != 1) return Error("Stock changed. Review your bag again.");
            order.Items.Add(new OrderItem { ProductId = p.Id, Name = p.Name, Original = p.Price, UnitPrice = basket.Unit(item), Quantity = item.Quantity });
        }
        order.Total = order.Items.Sum(i => i.Quantity * i.UnitPrice);
        db.Orders.Add(order);
        if (ticket.Buy == null) db.Items.RemoveRange(basket.Items);
        db.SaveChanges();
        mail.Queue(order);
        db.SaveChanges();
        tx.Commit();
        TempData["Success"] = "Payment approved. Your order has been placed.";
        return RedirectToAction(nameof(Orders), new { id = order.Id });
    }
    [HttpPost]
    public IActionResult Cancel(int id)
    {
        using var tx = db.Database.BeginTransaction();
        var order = db.Orders.Include(o => o.Items).SingleOrDefault(o => o.Id == id && o.ShopperId == Uid);
        if (order == null) return NotFound("Order not found for this account.");
        if (!order.Paid || order.Status is not (Stage.Pending or Stage.Processing))
            return Error("Only pending or processing orders can be cancelled.", "/Cart/Orders");
        order.Status = Stage.Cancelled;
        db.SaveChanges();
        foreach (var item in order.Items)
        {
            var changed = db.Products.Where(p => p.Id == item.ProductId && p.Stock <= int.MaxValue - item.Quantity)
                .ExecuteUpdate(set => set.SetProperty(p => p.Stock, p => p.Stock + item.Quantity));
            if (changed != 1) return Error("Inventory could not be restored. Order unchanged.", "/Cart/Orders");
            if (!db.Purchases(Uid).Any(o => o.Items.Any(i => i.ProductId == item.ProductId)))
                db.Reviews.Where(r => r.Owner == Uid && r.ProductId == item.ProductId).ExecuteDelete();
        }
        mail.Queue(order);
        db.SaveChanges();
        tx.Commit();
        TempData["Success"] = "Order cancelled. All units returned to stock.";
        return RedirectToAction(nameof(Orders));
    }
    public IActionResult Inbox() => View(db.Notices.Where(n => n.Owner == Uid).OrderByDescending(n => n.Id).ToList());

    public IActionResult Orders(int? id)
    {
        var orders = db.Orders.Include(o => o.Items).Where(o => o.ShopperId == Uid && (id == null || o.Id == id)).OrderByDescending(o => o.Id).ToList();
        if (id != null && orders.Count == 0) return NotFound("Order not found for this account.");
        return View(orders);
    }
}
