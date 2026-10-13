using MailKit;
using MailKit.Net.Smtp;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using SmtpMailShooter.Data;
using SmtpMailShooter.Helpers;
using SmtpMailShooter.Services;
using SmtpMailShooter.ViewModels;

namespace SmtpMailShooter.Controllers;

[Authorize(Roles = "Administrator")]
public sealed class MailController(AppDbContext db, SmtpEmailSender sender) : Controller
{

    private const int MaxFiles = 5;
    private const long MaxTotalBytes = 10 * 1024 * 1024;
    private static readonly string[] BlockedExtensions =
        { ".exe", ".bat", ".cmd", ".com", ".scr", ".msi", ".dll", ".js", ".vbs", ".ps1", ".jar", ".hta", ".lnk", ".reg", ".iso" };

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
    [RequestSizeLimit(11_000_000)]   // 10 MB of files + up to 200 KB body + form overhead
    public async Task<IActionResult> Index(SendMailViewModel model, CancellationToken cancellationToken)
    {
        var files = model.Attachments.Where(f => f.Length > 0).ToList();
        var attachmentError = ValidateAttachments(files);
        if (attachmentError is not null) ModelState.AddModelError(nameof(model.Attachments), attachmentError);

        if (!ModelState.IsValid) 
        {
            await LoadTemplatesAsync(model); 
            return View(model);
        }

        var config = await db.SmtpConfigurations.OrderBy(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        if (config is null)
        {
            TempData["Error"] = "Save SMTP settings before sending email.";
            return RedirectToAction("Index", "Config");
        }

        try
        {
            var to = RecipientParser.Parse(model.To);
            var cc = string.IsNullOrWhiteSpace(model.Cc) ? new List<MailboxAddress>() : RecipientParser.Parse(model.Cc);

            await sender.SendAsync(config, to, cc, model.Subject, model.HtmlBody, files, cancellationToken);
            TempData["Success"] = "Email sent successfully. No email content, attachments or recipient history was saved.";
            return RedirectToAction(nameof(Index));
        }
        catch (FormatException)
        {
            ModelState.AddModelError(string.Empty, "One or more email addresses are invalid. Separate addresses with commas (max 50 per field).");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            ModelState.AddModelError(string.Empty, "Email could not be sent. Check SMTP configuration and server connectivity, then try again."
                + (files.Count > 0 ? " Please re-attach your files." : ""));
        }

        await LoadTemplatesAsync(model);
        return View(model);
    }

    private async Task LoadTemplatesAsync(SendMailViewModel model)
        => model.Templates = await db.EmailTemplates.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new TemplateOption(x.Id, x.Name))
            .ToListAsync();

    private static string? ValidateAttachments(IReadOnlyList<IFormFile> files)
    {
        if (files.Count > MaxFiles) return $"Attach at most {MaxFiles} files.";
        if (files.Sum(f => f.Length) > MaxTotalBytes) return "Attachments must total 10 MB or less.";
        foreach (var f in files)
        {
            var name = Path.GetFileName(f.FileName);
            if (BlockedExtensions.Contains(Path.GetExtension(name), StringComparer.OrdinalIgnoreCase))
                return $"\"{name}\" is a blocked file type. Zip it first if you really need to send it.";
        }
        return null;
    }
}
