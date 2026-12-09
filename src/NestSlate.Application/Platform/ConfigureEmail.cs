using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Domain.Platform;

namespace NestSlate.Application.Platform;

/// <summary>
/// Saves the platform's e-mail server. Only the site administrator may send this (the endpoint requires the
/// <c>SiteAdmin</c> policy). The password is encrypted before it is stored.
/// </summary>
/// <param name="Host">SMTP host name.</param>
/// <param name="Port">SMTP port.</param>
/// <param name="Security">How the connection is secured.</param>
/// <param name="UserName">User name, or empty when the server needs no authentication.</param>
/// <param name="Password">New password in clear text; <c>null</c> keeps the stored one, empty removes it.</param>
/// <param name="FromAddress">Sender address.</param>
/// <param name="FromName">Sender name.</param>
/// <param name="UpdatedBy">The site administrator saving the settings.</param>
public sealed record ConfigureEmail(
    string Host,
    int Port,
    SmtpSecurity Security,
    string UserName,
    string? Password,
    string FromAddress,
    string FromName,
    Guid UpdatedBy) : ICommand;

/// <summary>Handles <see cref="ConfigureEmail"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="secrets">Encrypts the password.</param>
/// <param name="clock">The current time.</param>
internal sealed class ConfigureEmailHandler(INestSlateDb db, ISecretProtector secrets, IClock clock) : ICommandHandler<ConfigureEmail>
{
    /// <inheritdoc />
    public async Task Handle(ConfigureEmail command, CancellationToken ct)
    {
        var settings = await db.EmailSettings.SingleOrDefaultAsync(ct);
        if (settings is null)
        {
            settings = new EmailSettings(command.UpdatedBy, clock.UtcNow);
            db.EmailSettings.Add(settings);
        }

        var protectedPassword = string.IsNullOrEmpty(command.Password)
            ? null
            : secrets.Protect(SecretPurposes.SmtpPassword, command.Password);

        settings.Update(command.Host, command.Port, command.Security, command.UserName, protectedPassword,
            command.FromAddress, command.FromName, command.UpdatedBy, clock.UtcNow);
        if (command.Password is "") settings.ClearPassword();

        await db.SaveChangesAsync(ct);
    }
}
