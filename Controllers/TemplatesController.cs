using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmtpMailShooter.Data;
using SmtpMailShooter.Models;
using SmtpMailShooter.ViewModels;

namespace SmtpMailShooter.Controllers;

[Authorize(Roles = "Administrator")]
public sealed class TemplatesController(AppDbContext db) : Controller
{
    private const int PageSize = 10;

    [HttpGet("/Templates")]
    public async Task<IActionResult> Index(int page = 1)
    {
        var total = await db.EmailTemplates.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);   // handles ?page=999 or a page left empty after a delete

        var items = await db.EmailTemplates.AsNoTracking()
            .OrderBy(x => x.Name)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        return View(new TemplateListViewModel
        {
            Items = items,
            Page = page,
            PageSize = PageSize,
            TotalCount = total
        });
    }

    // Used by the compose page to load a template
    [HttpGet("/Templates/Get/{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var t = await db.EmailTemplates.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return t is null ? NotFound() : Json(new { subject = t.Subject, htmlBody = t.HtmlBody });
    }

    [HttpGet("/Templates/Create")]
    public IActionResult Create() => View("Form", new EmailTemplateViewModel());

    [HttpPost("/Templates/Create")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(250_000)]
    public async Task<IActionResult> Create(EmailTemplateViewModel model)
    {
        model.Name = model.Name?.Trim() ?? string.Empty;
        if (await db.EmailTemplates.AnyAsync(x => x.Name == model.Name))
            ModelState.AddModelError(nameof(model.Name), "A template with this name already exists.");
        if (!ModelState.IsValid) return View("Form", model);

        db.EmailTemplates.Add(new EmailTemplate
        {
            Name = model.Name,
            Subject = model.Subject?.Trim() ?? string.Empty,
            HtmlBody = model.HtmlBody,
            CreatedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        TempData["Success"] = "Template created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/Templates/Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var t = await db.EmailTemplates.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (t is null) return NotFound();
        return View("Form", new EmailTemplateViewModel { Id = t.Id, Name = t.Name, Subject = t.Subject, HtmlBody = t.HtmlBody });
    }

    [HttpPost("/Templates/Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(250_000)]
    public async Task<IActionResult> Edit(int id, EmailTemplateViewModel model)
    {
        var t = await db.EmailTemplates.FirstOrDefaultAsync(x => x.Id == id);
        if (t is null) return NotFound();

        model.Id = id;
        model.Name = model.Name?.Trim() ?? string.Empty;
        if (await db.EmailTemplates.AnyAsync(x => x.Name == model.Name && x.Id != id))
            ModelState.AddModelError(nameof(model.Name), "A template with this name already exists.");
        if (!ModelState.IsValid) return View("Form", model);

        t.Name = model.Name;
        t.Subject = model.Subject?.Trim() ?? string.Empty;
        t.HtmlBody = model.HtmlBody;
        t.UpdatedUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["Success"] = "Template updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Templates/Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int page = 1)
    {
        var t = await db.EmailTemplates.FirstOrDefaultAsync(x => x.Id == id);
        if (t is not null)
        {
            db.EmailTemplates.Remove(t);
            await db.SaveChangesAsync();
            TempData["Success"] = "Template deleted.";
        }
        return RedirectToAction(nameof(Index), new { page });
    }
}