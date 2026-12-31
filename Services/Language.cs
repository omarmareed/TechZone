using System.Text.RegularExpressions;
namespace TechZone.Services;
public static class Language
{
    public static string Detect(string text, string? choice) => choice is "ar" or "he" or "en" ? choice :
        Regex.IsMatch(text, "[ء-ي]") ? "ar" : Regex.IsMatch(text, "[א-ת]") ? "he" : "en";
    public static string Normalize(string text)
    {
        var q = text.ToLowerInvariant();
        for (var n = 0; n < 10; n++) q = q.Replace((char)('٠' + n), (char)('0' + n));
        foreach (var (pattern, word) in new[]{
            ("مقارنة|قارن|השווה|השוואה|תשווה","compare"),
            ("لابتوبات|لابتوب|حاسوب محمول|كمبيوتر محمول|מחשבים ניידים|מחשב נייד|לפטופ","laptop"),
            ("هواتف|هاتف|جوال|تلفون|موبايل|טלפונים|טלפון|סמארטפון","phone"),
            ("سماعات|سماعة|אוזניות","headphones"),("تابلت|جهاز لوحي|טאבלט","tablet"),
            ("أقل من|اقل من|تحت|أرخص من|מתחת ל|פחות מ","under"),
            ("حتى|بحد أقصى|עד","up to"),("جيجابايت|جيجا|גיגה","gb"),("رام|זיכרון","ram"),
            ("لاسلكي|אלחוטי","wireless"),("بلوتوث|בלוטות","bluetooth"),
            ("آيفون|ايفون|أيفون|אייפון","iphone"),("جالكسي|جالاكسي|גלקסי","galaxy"),
            ("برو|פרו","pro"),("سامسونج|סמסונג","samsung")
        }) q = Regex.Replace(q, pattern, " " + word + " ");
        return Regex.Replace(q, @"\s+", " ").Trim();
    }
}
