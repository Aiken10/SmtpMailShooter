using System.ComponentModel.DataAnnotations;

namespace SmtpMailShooter.ViewModels;

public sealed class LoginViewModel
{
    [Required, MaxLength(100)] public string Username { get; set; } = string.Empty;
    [Required, DataType(DataType.Password)] public string Password { get; set; } = string.Empty;
}
