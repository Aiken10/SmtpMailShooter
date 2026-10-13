using System.ComponentModel.DataAnnotations;

namespace SmtpMailShooter.ViewModels;

public sealed class EmailTemplateViewModel
{
    public int Id { get; set; }
    [Required, MaxLength(150)] public string Name { get; set; } = string.Empty;
    [MaxLength(300)] public string Subject { get; set; } = string.Empty;
    [Required, MaxLength(200000)] public string HtmlBody { get; set; } = string.Empty;
}