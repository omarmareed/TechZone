using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechZone.Data;
using TechZone.Models;
using TechZone.Services;
namespace TechZone.Controllers;

public record Question(string? Text, bool Fail = false, string? Lang = null);
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AIController(ShopDb db, Assistant assistant, ILogger<AIController> log) : Controller
{
    string? Uid => User.FindFirstValue(ClaimTypes.NameIdentifier);
    const string GuestKey = "guest-chat";
    List<Exchange> GuestHistory() => JsonSerializer.Deserialize<List<Exchange>>(HttpContext.Session.GetString(GuestKey) ?? "[]")!;
    void Save(Exchange e)
    {
        if (Uid is string owner)
        {
            e.Owner = owner;
            db.Exchanges.Add(e);
            db.SaveChanges();
        }
        else
        {
            var list = GuestHistory();
            list.Add(e);
            HttpContext.Session.SetString(GuestKey, JsonSerializer.Serialize(list.TakeLast(20)));
        }
    }
    static object Card(Product p, string? feature) => new
    {
        p.Id,
        p.Name,
        p.Specifications,
        p.Stock,
        price = p.Current.ToString("C"),
        unavailable = !string.IsNullOrWhiteSpace(feature) && !p.Specifications.Contains(feature, StringComparison.OrdinalIgnoreCase)
    };
    [HttpGet]
    public IActionResult History()
    {
        var owner = Uid;
        var records = owner == null ? GuestHistory() : db.Exchanges.AsNoTracking().Where(x => x.Owner == owner).OrderByDescending(x => x.Id).Take(50).ToList().AsEnumerable().Reverse().ToList();
        var catalog = db.Catalog.AsNoTracking().ToDictionary(p => p.Id);
        return Json(records.Select(x => new
        {
            x.Question,
            message = x.Answer,
            lang = x.Language,
            x.Created,
            products = x.ProductIds.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse)
                .Where(catalog.ContainsKey).Select(id => catalog[id])
                .Where(p => x.Intent != "recommend" || p.Available).Select(p => Card(p, x.Feature))
        }));
    }
    [HttpPost]
    public IActionResult Clear()
    {
        if (Uid is string owner) db.Exchanges.Where(x => x.Owner == owner).ExecuteDelete();
        else HttpContext.Session.Remove(GuestKey);
        return Ok(new { cleared = true });
    }
    [HttpPost]
    public async Task<IActionResult> Ask([FromBody] Question? question)
    {
        var q = question?.Text?.Trim();
        if (string.IsNullOrEmpty(q) || q.Length > 500) return BadRequest(new { message = "Enter a question of 1 to 500 characters." });
        var lang = Language.Detect(q, question?.Lang);
        string T(string en, string ar, string he) => lang == "ar" ? ar : lang == "he" ? he : en;
        var catalog = db.Catalog.AsNoTracking().ToList();
        // A model can only select from records that were actually sent in this request.
        var offered = catalog.Select(p => p.Id).ToHashSet();
        var message = "";
        Selection s;
        try
        {
            if (question!.Fail) throw new HttpRequestException("Demonstration failure");
            s = await assistant.Ask(q, catalog);
        }
        catch (Exception ex)
        {
            log.LogWarning("Assistant error: {Type}", ex.GetType().Name);
            return StatusCode(503, new { message = T("Assistant unavailable. You can still shop.", "المساعد غير متاح حاليًا. يمكنك متابعة التسوق.", "העוזר לא זמין כעת. ניתן להמשיך בקניות.") });
        }
        var current = db.Catalog.AsNoTracking().ToDictionary(p => p.Id);
        var products = s.Ids.Distinct().Where(offered.Contains).Where(current.ContainsKey).Select(id => current[id])
            .Where(p => s.Intent != "recommend" || (p.Available && Assistant.Matches(q, p)))
            .Take(s.Intent == "compare" ? 2 : s.Intent == "detail" ? 1 : 3).ToList();
        if (s.Intent == "compare" && products.Count < 2) products.Clear();
        if (products.Count == 0)
            message = T("No suitable products found.", "لم أجد منتجات مناسبة.", "לא נמצאו מוצרים מתאימים.");
        else
        {
            message = s.Intent == "compare" ? T("Compare these two products", "مقارنة المنتجين", "השוואה בין המוצרים") :
                s.Intent == "detail" ? T("Product details", "تفاصيل المنتج", "פרטי המוצר") : T("In-stock matches", "منتجات متوفرة تطابق طلبك", "מוצרים מתאימים במלאי");
            if (!string.IsNullOrWhiteSpace(s.Feature) && products.All(p=>!p.Specifications.Contains(s.Feature,StringComparison.OrdinalIgnoreCase)))
                message = T("The requested specification is unavailable.", "المواصفة المطلوبة غير متوفرة.", "המפרט המבוקש אינו זמין.");
            else
                message += T(". Any specification not listed is unavailable.", ". أي مواصفة غير مذكورة غير متوفرة.", ". מידע על מפרט שאינו מופיע אינו זמין.");
        }
        Save(new Exchange
        {
            Question = q,
            Answer = message,
            Feature = s.Feature,
            Language = lang,
            Intent = s.Intent,
            Created = DateTime.UtcNow,
            ProductIds = string.Join(",", products.Select(p => p.Id))
        });
        return Json(new { message, lang, mode = assistant.Connected ? "AI" : "Offline search", products = products.Select(p => Card(p, s.Feature)) });
    }
}
