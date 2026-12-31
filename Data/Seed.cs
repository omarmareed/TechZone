using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TechZone.Models;
namespace TechZone.Data;
public static class Seed
{
    public static async Task Init(IServiceProvider sp)
    {
        var db = sp.GetRequiredService<ShopDb>();
        await db.Database.EnsureCreatedAsync();
        Upgrade.Apply(db);
        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var users = sp.GetRequiredService<UserManager<Shopper>>();
        foreach (var role in new[] { "Administrator", "Customer" })
            if (!await roles.RoleExistsAsync(role)) await roles.CreateAsync(new IdentityRole(role));
        async Task Account(string email, string name, string password, string role)
        {
            if (await users.FindByEmailAsync(email) != null) return;
            var user = new Shopper { Email = email, UserName = email, FullName = name };
            if (!(await users.CreateAsync(user, password)).Succeeded || !(await users.AddToRoleAsync(user, role)).Succeeded)
                throw new InvalidOperationException("Could not create demo account.");
        }
        await Account("admin@techzone.test", "Lina Saleh", "Admin!2027", "Administrator");
        await Account("omar@techzone.test", "Omar Mareed", "Shop!2027", "Customer");
        await Account("maya@techzone.test", "Maya Cohen", "Shop!2027", "Customer");
        if (db.Products.Any()) return;
        var cats = new Dictionary<string, Category>();
        foreach (var line in File.ReadLines("Data/catalog.txt").Where(x => x.Length > 0))
        {
            var a = line.Split('|');
            if (!cats.ContainsKey(a[1])) cats[a[1]] = new Category { Name = a[1] };
            var p = new Product
            {
                Name = a[2],
                Category = cats[a[1]],
                ImageUrl = $"/images/{a[0]}.webp",
                Price = decimal.Parse(a[3], System.Globalization.CultureInfo.InvariantCulture),
                Stock = int.Parse(a[4]),
                Specifications = a[5],
                Description = a[6],
                Discount = int.Parse(a[7])
            };
            if (p.Discount > 0) { p.Starts = DateTime.Today; p.Ends = DateTime.Today.AddDays(7); }
            db.Products.Add(p);
        }
        await db.SaveChangesAsync();
    }
}
