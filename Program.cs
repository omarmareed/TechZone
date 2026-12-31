using TechZone.Data;
using TechZone.Models;
using TechZone.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("en-US");
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<ShopDb>(o => o.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddIdentity<Shopper, IdentityRole>(o =>
{
    o.User.RequireUniqueEmail = true;
    o.Password.RequiredLength = 8;
}).AddEntityFrameworkStores<ShopDb>().AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Account/Login";
    o.AccessDeniedPath = "/Account/Denied";
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o => o.Cookie.SecurePolicy = CookieSecurePolicy.Always);
builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddHttpClient<Assistant>(c => c.Timeout = TimeSpan.FromSeconds(60));
builder.Services.AddScoped<Notifications>();
builder.Services.AddHostedService<MailWorker>();
var app = builder.Build();
using (var scope = app.Services.CreateScope()) await Seed.Init(scope.ServiceProvider);
app.UseExceptionHandler(handler => handler.Run(async ctx =>
{
    ctx.Response.StatusCode = 500;
    await ctx.Response.WriteAsync("The operation could not be completed. Check your orders before retrying a payment.");
}));
app.UseStatusCodePages("text/plain", "Request failed ({0}). Check your input or refresh the page and try again.");
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Shop}/{action=Index}/{id?}");
app.Run();
