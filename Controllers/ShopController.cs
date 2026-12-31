using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using TechZone.Data;
using TechZone.Models;
using TechZone.ViewModels;
namespace TechZone.Controllers;

public class ShopController(ShopDb db) : Controller
{
    private List<Product> Recommendations(string uid, List<Product> catalog)
    {
        var purchases = db.Purchases(uid).SelectMany(o => o.Items).Select(i => new { i.ProductId, i.Product.CategoryId, i.Quantity, i.UnitPrice }).ToList();
        var favorites = purchases.GroupBy(i => i.CategoryId).ToDictionary(g => g.Key, g => new
        {
            Units = g.Sum(i => (long)i.Quantity),
            Average = g.Sum(i => i.UnitPrice * i.Quantity) / g.Sum(i => (long)i.Quantity)
        });
        var bought = purchases.Select(i => i.ProductId).ToHashSet();
        var ranked = catalog.Where(p => p.Available && !bought.Contains(p.Id) && favorites.ContainsKey(p.CategoryId))
            .OrderByDescending(p => favorites[p.CategoryId].Units)
            .ThenBy(p => Math.Abs(p.Current - favorites[p.CategoryId].Average)).ThenBy(p => p.Id);
        return ranked.Take(3).ToList();
    }

    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Index(string? q, int? category, decimal? min, decimal? max, bool stock, bool sale, string? sort)
    {
        if (!ModelState.IsValid || min < 0 || max < 0 || min > max)
        {
            TempData["Error"] = "Enter a valid price range, with the minimum first.";
            return RedirectToAction(nameof(Index));
        }
        var catalog = db.Catalog.OrderBy(p => p.Id).ToList();
        var recommendations = new List<Product>();
        if (User.IsInRole("Customer") && User.FindFirstValue(ClaimTypes.NameIdentifier) is string uid
            && string.IsNullOrWhiteSpace(q) && category==null && min==null && max==null
            && !stock && !sale && string.IsNullOrEmpty(sort))
            recommendations = Recommendations(uid, catalog);
        var results = catalog.AsEnumerable();
        if (category != null) results = results.Where(p => p.CategoryId == category);
        if (!string.IsNullOrWhiteSpace(q))
            results = results.Where(p => $"{p.Name} {p.Description} {p.Specifications} {p.Category!.Name}".Contains(q.Trim(), StringComparison.OrdinalIgnoreCase));
        if (stock) results = results.Where(p => p.Stock > 0);
        if (sale) results = results.Where(p => p.OnSale);
        if (min != null) results = results.Where(p => p.Current >= min);
        if (max != null) results = results.Where(p => p.Current <= max);
        if (sort == "popular")
        {
            var sales = db.Orders.Where(o => o.Paid).SelectMany(o => o.Items).GroupBy(i => i.ProductId)
                .Select(g => new { Id = g.Key, Qty = g.Sum(i => (long)i.Quantity) }).ToDictionary(x => x.Id, x => x.Qty);
            results = results.OrderByDescending(p => sales.GetValueOrDefault(p.Id));
        }
        else if (sort == "low") results = results.OrderBy(p => p.Current);
        else if (sort == "high") results = results.OrderByDescending(p => p.Current);
        return View("Gallery", new Gallery(results.ToList(), db.Categories.OrderBy(c => c.Id).ToList(), catalog.Count, recommendations,
            catalog.Where(p => p.Available).OrderByDescending(p => p.Price - p.Current).ThenBy(p => p.Id).FirstOrDefault()));
    }
    [Authorize(Roles = "Customer"), HttpPost]
    public IActionResult Rate(int id, int rating, string? comment)
    {
        var uid = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        using var tx = db.Database.BeginTransaction();
        if (!db.Catalog.Any(p => p.Id == id) || !db.Purchases(uid).Any(o => o.Items.Any(i => i.ProductId == id)))
            return StatusCode(403, "Only verified purchasers can review this item.");
        comment = comment?.Trim();
        if (rating is < 1 or > 5 || string.IsNullOrWhiteSpace(comment) || comment.Length > 500)
        {
            TempData["Error"] = "Choose 1–5 stars and enter a comment of up to 500 characters.";
        }
        else
        {
            var review = db.Reviews.SingleOrDefault(r => r.Owner == uid && r.ProductId == id);
            if (review == null)
            {
                var name = db.Users.Find(uid)!.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
                review = new Review { Owner = uid, ProductId = id, Author = name ?? "Customer" };
                db.Reviews.Add(review);
            }
            review.Rating = rating;
            review.Comment = comment;
            review.Updated = DateTime.Now;
            db.SaveChanges(); tx.Commit();
            TempData["Success"] = "Your review was saved.";
        }
        return RedirectToAction(nameof(Details), new { id });
    }
    public IActionResult Details(int id)
    {
        var product = db.Catalog.SingleOrDefault(x => x.Id == id);
        var uid = User.FindFirstValue(ClaimTypes.NameIdentifier);
        ViewBag.CanReview = uid != null && db.Purchases(uid).Any(o => o.Items.Any(i => i.ProductId == id));
        ViewBag.Reviews = db.Reviews.Where(r => r.ProductId == id).OrderByDescending(r => r.Updated).ToList();
        var previous = HttpContext.Session.GetInt32("LastProduct");
        if (product != null && previous != id)
        {
            if (previous != null) ViewBag.Recent = db.Catalog.FirstOrDefault(x => x.Id == previous);
            HttpContext.Session.SetInt32("LastProduct", id);
        }
        return product == null ? NotFound("This product is no longer listed.") : View(product);
    }
}
