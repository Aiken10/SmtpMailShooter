using MailKit;
using MailKit.Net.Smtp;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using SmtpMailShooter.Data;
using SmtpMailShooter.Services;
using SmtpMailShooter.ViewModels;

namespace SmtpMailShooter.Controllers;

[Authorize(Roles = "Administrator")]
public sealed class MailController(AppDbContext db, SmtpEmailSender sender) : Controller
{
    [HttpGet("/SendMail")]
    public async Task<IActionResult> Index()
    {
        if (!await db.SmtpConfigurations.AnyAsync())
        {
            TempData["Error"] = "Save SMTP settings before sending email.";
            return RedirectToAction("Index", "Config");
        }
        var model = new SendMailViewModel();
        await LoadTemplatesAsync(model);
        return View(model);
    }

    [HttpPost("/SendMail")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(250_000)]
    public async Task<IActionResult> Index(SendMailViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) { await LoadTemplatesAsync(model); return View(model); }
        var config = await db.SmtpConfigurations.OrderBy(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        if (config is null)
        {
            TempData["Error"] = "Save SMTP settings before sending email.";
            return RedirectToAction("Index", "Config");
        }

        try
        {
            ValidateAddressList(model.To);
            if (!string.IsNullOrWhiteSpace(model.Cc)) ValidateAddressList(model.Cc);
            await sender.SendAsync(config, model.To, model.Cc, model.Subject, model.HtmlBody, cancellationToken);
            TempData["Success"] = "Email sent successfully. No email content or recipient history was saved.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            ModelState.AddModelError(string.Empty, "Email could not be sent. Check SMTP configuration and server connectivity, then try again.");
            await LoadTemplatesAsync(model);
            return View(model);
        }
    }

    private async Task LoadTemplatesAsync(SendMailViewModel model)
        => model.Templates = await db.EmailTemplates.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new TemplateOption(x.Id, x.Name))
            .ToListAsync();

    private static void ValidateAddressList(string value)
    {
        var entries = value.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (entries.Length == 0 || entries.Length > 50) throw new FormatException("Invalid recipient count.");
        foreach (var entry in entries) _ = MailboxAddress.Parse(entry);
    }
}
