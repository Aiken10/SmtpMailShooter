using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;

namespace SmtpMailShooter.ViewModels;

public sealed class SendMailViewModel
{
    [Required, MaxLength(4000)] public string To { get; set; } = string.Empty;
    [MaxLength(4000)] public string? Cc { get; set; }
    [Required, MaxLength(300)] public string Subject { get; set; } = string.Empty;
    [Required, MaxLength(200000)] public string HtmlBody { get; set; } = string.Empty;
    [BindNever] public List<TemplateOption> Templates { get; set; } = new();
    public List<IFormFile> Attachments { get; set; } = new();
}

public sealed record TemplateOption(int Id, string Name);