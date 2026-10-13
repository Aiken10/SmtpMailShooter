using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using SmtpMailShooter.Models;

namespace SmtpMailShooter.Services;

public sealed class SmtpEmailSender(SmtpCredentialProtector protector)
{
    public async Task SendAsync(SmtpConfiguration config, string to, string? cc, string subject, string htmlBody, CancellationToken cancellationToken)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(config.FromName ?? string.Empty, config.FromEmail));
        AddAddresses(message.To, to);
        if (!string.IsNullOrWhiteSpace(cc)) AddAddresses(message.Cc, cc);
        message.Subject = subject;
        var body = new BodyBuilder { HtmlBody = htmlBody };
        message.Body = body.ToMessageBody();

        using var client = new SmtpClient();
        // Certificate validation remains enabled. Never use a permissive certificate callback.
        var socketOption = config.UseStartTls ? SecureSocketOptions.StartTls : SecureSocketOptions.SslOnConnect;
        await client.ConnectAsync(config.Host, config.Port, socketOption, cancellationToken);
        await client.AuthenticateAsync(config.Username, protector.Unprotect(config.EncryptedPassword), cancellationToken);
        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }

    private static void AddAddresses(InternetAddressList list, string addresses)
    {
        foreach (var raw in addresses.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            list.Add(MailboxAddress.Parse(raw));
    }
}
