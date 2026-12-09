using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using MimeKit;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Platform;
using NestSlate.Domain.Platform;

namespace NestSlate.Infrastructure.Email;

/// <summary>
/// Sends e-mail over SMTP with MailKit, using the server the site administrator saved in NestSlate Admin.
/// In Development only, when nothing is saved, it falls back to <c>Email:DevelopmentSmtp</c> (Mailpit in Docker).
/// NestSlate runs fine without any e-mail server: features that need e-mail check <see cref="IsConfiguredAsync"/>.
/// </summary>
/// <param name="db">Reads the saved settings.</param>
/// <param name="secrets">Decrypts the SMTP password.</param>
/// <param name="configuration">Holds the Development fallback.</param>
/// <param name="environment">Tells whether the fallback may be used.</param>
internal sealed class SmtpEmailSender(INestSlateDb db, ISecretProtector secrets, IConfiguration configuration, IHostEnvironment environment)
    : IEmailSender
{
    /// <inheritdoc />
    public async Task<bool> IsConfiguredAsync(CancellationToken ct = default) => await ResolveAsync(ct) is not null;

    /// <inheritdoc />
    public async Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        var server = await ResolveAsync(ct) ?? throw new EmailNotConfiguredException();

        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(server.FromName, server.FromAddress));
        mime.To.Add(MailboxAddress.Parse(message.To));
        mime.Subject = message.Subject;
        mime.Body = new BodyBuilder { TextBody = message.TextBody, HtmlBody = message.HtmlBody }.ToMessageBody();

        using var smtp = new SmtpClient();
        await smtp.ConnectAsync(server.Host, server.Port, server.Security switch
        {
            SmtpSecurity.StartTls => SecureSocketOptions.StartTls,
            SmtpSecurity.SslOnConnect => SecureSocketOptions.SslOnConnect,
            _ => SecureSocketOptions.None,
        }, ct);
        if (!string.IsNullOrEmpty(server.UserName)) await smtp.AuthenticateAsync(server.UserName, server.Password ?? "", ct);
        await smtp.SendAsync(mime, ct);
        await smtp.DisconnectAsync(quit: true, ct);
    }

    /// <summary>The saved settings, or the Development fallback, or <c>null</c> when e-mail is off.</summary>
    private async Task<SmtpServer?> ResolveAsync(CancellationToken ct)
    {
        var saved = await db.EmailSettings.AsNoTracking().SingleOrDefaultAsync(ct);
        if (saved is not null)
        {
            var password = saved.PasswordProtected is null ? null : secrets.Unprotect(SecretPurposes.SmtpPassword, saved.PasswordProtected);
            return new SmtpServer(saved.Host, saved.Port, saved.Security, saved.UserName, password, saved.FromAddress, saved.FromName);
        }

        var dev = configuration.GetSection("Email:DevelopmentSmtp");
        if (!environment.IsDevelopment() || string.IsNullOrEmpty(dev["Host"])) return null;
        return new SmtpServer(dev["Host"]!, dev.GetValue("Port", 1026), SmtpSecurity.None, "", null,
            dev["FromAddress"] ?? "noreply@nestslate.local", dev["FromName"] ?? "NestSlate (dev)");
    }

    /// <summary>A resolved SMTP server with the password in clear text, kept only for one send.</summary>
    private sealed record SmtpServer(string Host, int Port, SmtpSecurity Security, string UserName, string? Password,
        string FromAddress, string FromName);
}
