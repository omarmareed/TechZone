using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using TechZone.Models;
using TechZone.ViewModels;
namespace TechZone.Controllers;

public class AccountController(UserManager<Shopper> users, SignInManager<Shopper> sign) : Controller
{
    [HttpGet] public IActionResult Login() => View("Account", new Credentials());
    [HttpGet] public IActionResult Register() => View("Account", new Credentials());
    [HttpPost]
    public async Task<IActionResult> Login(Credentials m, string? returnUrl)
    {
        if (ModelState.IsValid)
        {
            var result = await sign.PasswordSignInAsync(m.Email, m.Password, false, true);
            if (result.Succeeded) return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/");
            ModelState.AddModelError("", result.IsLockedOut ? "Too many attempts. Try again later." : "Incorrect email or password.");
        }
        return View("Account", m);
    }
    [HttpPost]
    public async Task<IActionResult> Register(Credentials m)
    {
        if (string.IsNullOrWhiteSpace(m.FullName)) ModelState.AddModelError("FullName", "Enter your name.");
        if (ModelState.IsValid)
        {
            var u = new Shopper { FullName = m.FullName!.Trim(), Email = m.Email, UserName = m.Email };
            var result = await users.CreateAsync(u, m.Password);
            if (result.Succeeded)
            {
                var role = await users.AddToRoleAsync(u, "Customer");
                if (role.Succeeded) { await sign.SignInAsync(u, false); return Redirect("/"); }
                await users.DeleteAsync(u);
                result = role;
            }
            foreach (var e in result.Errors) ModelState.AddModelError("", e.Description);
        }
        return View("Account", m);
    }
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        HttpContext.Session.Clear();
        await sign.SignOutAsync();
        return Redirect("/");
    }
    public IActionResult Denied() { Response.StatusCode = 403; return View(); }
}
