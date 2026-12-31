using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TechZone.Data;
using TechZone.Models;
using TechZone.ViewModels;
namespace TechZone.Controllers;

[Authorize(Roles = "Administrator")]
public class AdminController(ShopDb db, UserManager<Shopper> users, TechZone.Services.Notifications mail) : Controller
{
    public async Task<IActionResult> Index() => View("Admin", new Dashboard(
        db.Products.Include(x => x.Category).Where(p => !p.IsDeleted).ToList(), db.Categories.ToList(),
        (await users.GetUsersInRoleAsync("Customer")).ToList(), db.Orders.Include(x => x.Shopper).Include(x => x.Items).OrderByDescending(o => o.Id).ToList()));
    IActionResult Back(string section, string message, bool error = false)
    {
        TempData[error ? "Error" : "Success"] = message;
        return Redirect("/Admin#" + section);
    }
    IActionResult Editor(Product p)
    {
        ViewBag.Categories = db.Categories.ToList();
        return View("Edit", p);
    }
    [HttpGet]
    public IActionResult Edit(int id)
    {
        var p = id == 0 ? new Product() : db.Products.SingleOrDefault(x => x.Id == id && !x.IsDeleted);
        return p == null ? NotFound("Product not found.") : Editor(p);
    }
    [HttpPost]
    public IActionResult Save([Bind("Id,Name,Description,Specifications,ImageUrl,CategoryId,Price,Stock,Discount,Starts,Ends,IsHidden")] Product p, int originalStock)
    {
        if (!db.Categories.Any(c => c.Id == p.CategoryId)) ModelState.AddModelError("CategoryId", "Choose an existing category.");
        if (Math.Round(p.Price, 2) != p.Price) ModelState.AddModelError("Price", "Use at most two decimal places.");
        if (!ModelState.IsValid) { ViewBag.Original = originalStock; return Editor(p); }
        if (p.Discount > 0)
        {
            if (p.Starts == null || p.Ends == null || p.Ends <= p.Starts || p.Ends - p.Starts > TimeSpan.FromDays(7))
                ModelState.AddModelError("Ends", "Choose a positive period of at most seven days.");
            if (p.Price * (100 - p.Discount) / 100 < 0.005m) ModelState.AddModelError("Discount", "Sale price must be at least one cent.");
        }
        else { p.Starts = null; p.Ends = null; }
        if (!ModelState.IsValid) { ViewBag.Original = originalStock; return Editor(p); }
        if (p.Id == 0) db.Products.Add(p);
        else
        {
            var current = db.Products.SingleOrDefault(x => x.Id == p.Id && !x.IsDeleted);
            if (current == null) return NotFound("Product not found.");
            if (current.Stock != originalStock) return Back("inventory", "Stock changed while editing. Reopen the product.", true);
            db.Entry(current).CurrentValues.SetValues(p);
        }
        try { db.SaveChanges(); } catch (DbUpdateConcurrencyException) { return Back("inventory", "Inventory changed. Reload the product.", true); }
        return Back("inventory", "Product saved.");
    }
    [HttpPost]
    public IActionResult Remove(int id)
    {
        var p = db.Products.Find(id);
        if (p == null || p.IsDeleted) return Back("inventory", "Product no longer exists.", true);
        p.IsDeleted = true;
        db.SaveChanges();
        return Back("inventory", "Product removed. Previous orders are preserved.");
    }
    [HttpPost]
    public IActionResult Category(int id, string? name, bool remove = false)
    {
        using var tx = db.Database.BeginTransaction();
        var c = id == 0 ? new Category() : db.Categories.Find(id);
        if (c == null) return Back("categories", "Unknown category.", true);
        if (remove)
        {
            if (id == 0 || db.Categories.Count() <= 4 || db.Products.Any(p => p.CategoryId == id))
                return Back("categories", "Keep at least four categories. Only unused categories can be deleted.", true);
            db.Categories.Remove(c);
        }
        else
        {
            name = name?.Trim();
            if (name == null || name.Length is < 2 or > 45 || db.Categories.Any(x => x.Id != id && x.Name.ToLower() == name.ToLower()))
                return Back("categories", "Choose a unique category name of 2–45 characters.", true);
            c.Name = name;
            if (id == 0) db.Categories.Add(c);
        }
        db.SaveChanges();
        tx.Commit();
        return Back("categories", "Categories updated.");
    }
    [HttpPost]
    public IActionResult Status(int id, Stage? status)
    {
        using var tx = db.Database.BeginTransaction();
        var order = db.Orders.Include(o => o.Items).SingleOrDefault(o => o.Id == id);
        if (order == null || status == null || !Enum.IsDefined(status.Value)) return Back("orders", "Invalid order or status.", true);
        if (order.Status == Stage.Cancelled || status == Stage.Cancelled || status.Value <= order.Status)
            return Back("orders", "Select a later shipping status. Cancelled orders stay closed.", true);
        order.Status = status.Value;
        mail.Queue(order);
        db.SaveChanges();
        tx.Commit();
        return Back("orders", "Order status updated.");
    }
}
