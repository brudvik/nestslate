using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Domain.Platform;

namespace NestSlate.Application.Platform;

/// <summary>Reads the e-mail server settings for NestSlate Admin. The password is never returned, only whether one is set.</summary>
public sealed record GetEmailSettings : IQuery<EmailSettingsView?>;

/// <summary>The e-mail server settings as shown in NestSlate Admin.</summary>
/// <param name="Host">SMTP host name.</param>
/// <param name="Port">SMTP port.</param>
/// <param name="Security">How the connection is secured.</param>
/// <param name="UserName">User name, or empty.</param>
/// <param name="HasPassword">Whether a password is stored.</param>
/// <param name="FromAddress">Sender address.</param>
/// <param name="FromName">Sender name.</param>
/// <param name="UpdatedAtUtc">When the settings were last changed, in UTC.</param>
public sealed record EmailSettingsView(
    string Host,
    int Port,
    SmtpSecurity Security,
    string UserName,
    bool HasPassword,
    string FromAddress,
    string FromName,
    DateTime UpdatedAtUtc);

/// <summary>Handles <see cref="GetEmailSettings"/>.</summary>
/// <param name="db">The model, read without tracking.</param>
internal sealed class GetEmailSettingsHandler(INestSlateDb db) : IQueryHandler<GetEmailSettings, EmailSettingsView?>
{
    /// <inheritdoc />
    public Task<EmailSettingsView?> Handle(GetEmailSettings query, CancellationToken ct) =>
        db.EmailSettings.AsNoTracking()
            .Select(s => new EmailSettingsView(s.Host, s.Port, s.Security, s.UserName, s.PasswordProtected != null,
                s.FromAddress, s.FromName, s.UpdatedAtUtc))
            .SingleOrDefaultAsync(ct);
}
