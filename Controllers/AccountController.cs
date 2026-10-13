using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using SmtpMailShooter.Data;
using SmtpMailShooter.Helpers;
using SmtpMailShooter.Models;
using SmtpMailShooter.ViewModels;

namespace SmtpMailShooter.Controllers;

public sealed class AccountController(AppDbContext db, IPasswordHasher<AdminUser> passwordHasher) : Controller
{
    [HttpGet("/Login")]
    public IActionResult Login() => User.Identity?.IsAuthenticated == true ? RedirectToAction("Index", "Mail") : View(new LoginViewModel());

    [HttpPost("/Login")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var admin = await db.AdminUsers.SingleOrDefaultAsync(x => x.Username == model.Username.Trim());
        if (admin is null || passwordHasher.VerifyHashedPassword(admin, admin.PasswordHash, model.Password) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(string.Empty, "Invalid username or password.");
            return View(model);
        }

        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, admin.Id.ToString()), new Claim(ClaimTypes.Name, admin.Username), new Claim(ClaimTypes.Role, "Administrator") };
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)),
            new AuthenticationProperties { IsPersistent = false, AllowRefresh = true });
        return RedirectToAction("Index", "Mail");
    }

    [Authorize(Roles = "Administrator")]
    [HttpGet("/ChangePassword")]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [Authorize(Roles = "Administrator")]
    [HttpPost("/ChangePassword")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var admin = await db.AdminUsers.SingleOrDefaultAsync(x => x.Id == id);
        if (admin is null) return RedirectToAction(nameof(Login));

        // current password
        if (passwordHasher.VerifyHashedPassword(admin, admin.PasswordHash, model.CurrentPassword) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(nameof(model.CurrentPassword), "Current password is incorrect.");
            return View(model);
        }

        var newUsername = model.NewUsername?.Trim();
        var usernameChanged = !string.IsNullOrEmpty(newUsername) && newUsername != admin.Username;
        var passwordChanged = !string.IsNullOrEmpty(model.NewPassword);

        if (!usernameChanged && !passwordChanged)
        {
            ModelState.AddModelError(string.Empty, "Enter a new username, a new password, or both.");
            return View(model);
        }

        if (usernameChanged && await db.AdminUsers.AnyAsync(x => x.Username == newUsername && x.Id != admin.Id))
        {
            ModelState.AddModelError(nameof(model.NewUsername), "This username is already taken.");
            return View(model);
        }
        var effectiveUsername = usernameChanged ? newUsername! : admin.Username;

        if (passwordChanged)
        {
            var policyErrors = PasswordPolicy.Validate(model.NewPassword, effectiveUsername);
            if (policyErrors.Count > 0)
            {
                ModelState.AddModelError(nameof(model.NewPassword), string.Join(" ", policyErrors));
                return View(model);
            }

            if (passwordHasher.VerifyHashedPassword(admin, admin.PasswordHash, model.NewPassword!) != PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(nameof(model.NewPassword), "New password must be different from the current one.");
                return View(model);
            }

            admin.PasswordHash = passwordHasher.HashPassword(admin, model.NewPassword!);
        }

        if (usernameChanged) admin.Username = effectiveUsername;
        await db.SaveChangesAsync();

        if (usernameChanged)
        {
            var claims = new[] { new Claim(ClaimTypes.NameIdentifier, admin.Id.ToString()), new Claim(ClaimTypes.Name, admin.Username), new Claim(ClaimTypes.Role, "Administrator") };
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)),
                new AuthenticationProperties { IsPersistent = false, AllowRefresh = true });
        }

        TempData["Success"] = (usernameChanged, passwordChanged) switch
        {
            (true, true) => "Username and password updated.",
            (true, false) => "Username updated.",
            _ => "Password changed successfully."
        };
        return RedirectToAction("Index", "Mail");
    }

    [HttpPost("/Logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }
}