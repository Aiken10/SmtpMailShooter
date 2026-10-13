using System.ComponentModel.DataAnnotations;

namespace SmtpMailShooter.Models;

public sealed class AdminUser
{
    public int Id { get; set; }
    [Required, MaxLength(100)] public string Username { get; set; } = string.Empty;
    [Required, MaxLength(500)] public string PasswordHash { get; set; } = string.Empty;
    public DateTime CreatedUtc { get; set; }
}
