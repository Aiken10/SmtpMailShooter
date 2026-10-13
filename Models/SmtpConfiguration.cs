using System.ComponentModel.DataAnnotations;

namespace SmtpMailShooter.Models;

public sealed class SmtpConfiguration
{
    public int Id { get; set; }
    [Required, MaxLength(255)] public string Host { get; set; } = string.Empty;
    [Range(1, 65535)] public int Port { get; set; } = 587;
    [Required, MaxLength(255)] public string Username { get; set; } = string.Empty;
    [Required, MaxLength(4000)] public string EncryptedPassword { get; set; } = string.Empty;
    public bool UseStartTls { get; set; } = true;
    [Required, EmailAddress, MaxLength(320)] public string FromEmail { get; set; } = string.Empty;
    [MaxLength(200)] public string FromName { get; set; } = string.Empty;
    public DateTime UpdatedUtc { get; set; }
}
