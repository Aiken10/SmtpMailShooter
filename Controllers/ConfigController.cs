using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmtpMailShooter.Data;
using SmtpMailShooter.Models;
using SmtpMailShooter.Services;
using SmtpMailShooter.ViewModels;

namespace SmtpMailShooter.Controllers;

[Authorize(Roles = "Administrator")]
public sealed class ConfigController(AppDbContext db, SmtpCredentialProtector protector) : Controller
{
    [HttpGet("/Config")]
    public async Task<IActionResult> Index()
    {
        var config = await db.SmtpConfigurations.OrderBy(x => x.Id).FirstOrDefaultAsync();
        return View(config is null ? new SmtpConfigViewModel() : new SmtpConfigViewModel
        {
            Host = config.Host, Port = config.Port, Username = config.Username, UseStartTls = config.UseStartTls,
            FromEmail = config.FromEmail, FromName = config.FromName, HasSavedPassword = true
        });
    }

    [HttpPost("/Config")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(SmtpConfigViewModel model)
    {
        var existing = await db.SmtpConfigurations.OrderBy(x => x.Id).FirstOrDefaultAsync();
        if (string.IsNullOrWhiteSpace(model.Password) && existing is null)
            ModelState.AddModelError(nameof(model.Password), "SMTP password is required for the first save.");
        if (!ModelState.IsValid)
        {
            model.HasSavedPassword = existing is not null;
            return View(model);
        }

        var config = existing ?? new SmtpConfiguration();
        config.Host = model.Host.Trim(); config.Port = model.Port; config.Username = model.Username.Trim();
        config.UseStartTls = model.UseStartTls; config.FromEmail = model.FromEmail.Trim();
        config.FromName = model.FromName.Trim(); config.UpdatedUtc = DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(model.Password)) config.EncryptedPassword = protector.Protect(model.Password);
        if (existing is null) db.SmtpConfigurations.Add(config);
        await db.SaveChangesAsync();
        TempData["Success"] = "SMTP configuration saved.";
        return RedirectToAction(nameof(Index));
    }
}
