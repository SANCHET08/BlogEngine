using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

namespace BlogEngine.Controllers;

public class AccountController(IConfiguration config) : Controller
{
    [HttpGet]
    public IActionResult Login() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string username, string password)
    {
        var account = config.GetSection("BlogAccounts").GetChildren()
            .FirstOrDefault(a => string.Equals(a.Key, username, StringComparison.OrdinalIgnoreCase));
        if (account?["Role"] is not ("Writer" or "Admin") || account["Hash"] is not string hash ||
            string.IsNullOrEmpty(password) ||
            new PasswordHasher<string>().VerifyHashedPassword(account.Key, hash, password)
                == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "Check your username and password.");
            return View();
        }
        var identity = new ClaimsIdentity(new[] {
            new Claim(ClaimTypes.Name, account.Key), new Claim(ClaimTypes.Role, account["Role"]!)
        }, "Blog");
        await HttpContext.SignInAsync("Blog", new ClaimsPrincipal(identity));
        return RedirectToAction("Desk", "Article");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync("Blog");
        return RedirectToAction("Index", "Home");
    }
}
