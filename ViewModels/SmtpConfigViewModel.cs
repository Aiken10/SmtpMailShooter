using System.ComponentModel.DataAnnotations;

namespace SmtpMailShooter.ViewModels;

public sealed class SmtpConfigViewModel
{
    [Required, MaxLength(255)] public string Host { get; set; } = string.Empty;
    [Range(1, 65535)] public int Port { get; set; } = 587;
    [Required, MaxLength(255)] public string Username { get; set; } = string.Empty;
    [DataType(DataType.Password)] public string Password { get; set; } = string.Empty;
    public bool UseStartTls { get; set; } = true;
    [Required, EmailAddress, MaxLength(320)] public string FromEmail { get; set; } = string.Empty;
    [MaxLength(200)] public string FromName { get; set; } = string.Empty;
    public bool HasSavedPassword { get; set; }
}
