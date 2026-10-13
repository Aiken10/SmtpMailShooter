using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using SmtpMailShooter.Models;

namespace SmtpMailShooter.Services;

public sealed class SmtpEmailSender(SmtpCredentialProtector protector)
{
    public async Task SendAsync(SmtpConfiguration config, IEnumerable<MailboxAddress> to, IEnumerable<MailboxAddress> cc,
        string subject, string htmlBody, IReadOnlyList<IFormFile> attachments, CancellationToken cancellationToken)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(config.FromName ?? string.Empty, config.FromEmail));
        message.To.AddRange(to);
        message.Cc.AddRange(cc);
        message.Subject = subject;

        var body = new BodyBuilder { HtmlBody = htmlBody };
        foreach (var file in attachments)
        {
            using var ms = new MemoryStream();
            await file.CopyToAsync(ms, cancellationToken);
            var fileName = Path.GetFileName(file.FileName);
            body.Attachments.Add(fileName, ms.ToArray(), ContentType.Parse(MimeTypes.GetMimeType(fileName)));
        }
        message.Body = body.ToMessageBody();

        using var client = new SmtpClient { Timeout = 60_000 };
        var socketOption = config.UseStartTls ? SecureSocketOptions.StartTls : SecureSocketOptions.SslOnConnect;
        await client.ConnectAsync(config.Host, config.Port, socketOption, cancellationToken);
        await client.AuthenticateAsync(config.Username, protector.Unprotect(config.EncryptedPassword), cancellationToken);
        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}
