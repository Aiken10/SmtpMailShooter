using Microsoft.AspNetCore.DataProtection;

namespace SmtpMailShooter.Services;

public sealed class SmtpCredentialProtector(IDataProtectionProvider provider)
{
    private readonly IDataProtector _protector = provider.CreateProtector("OrionLegals.SmtpMailShooter.SmtpPassword.v1");
    public string Protect(string plaintext) => _protector.Protect(plaintext);
    public string Unprotect(string protectedValue) => _protector.Unprotect(protectedValue);
}
