using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Domain.Common;
using NestSlate.Domain.Platform;

namespace NestSlate.Application.Platform;

/// <summary>
/// Sets or clears the Min Renovasjon key the site administrator got from Norkart. Site administrators only (the endpoint
/// checks). The key is stored encrypted and never shown again, like the e-mail password.
/// </summary>
/// <param name="Key">The key; empty clears it.</param>
/// <param name="UpdatedBy">The site administrator.</param>
public sealed record ConfigureWasteKey(string? Key, Guid UpdatedBy) : ICommand;

/// <summary>Handles <see cref="ConfigureWasteKey"/>.</summary>
/// <param name="db">The database.</param>
/// <param name="secrets">Encrypts the key.</param>
/// <param name="clock">The current time.</param>
internal sealed class ConfigureWasteKeyHandler(INestSlateDb db, ISecretProtector secrets, IClock clock) : ICommandHandler<ConfigureWasteKey>
{
    /// <inheritdoc />
    /// <exception cref="DomainException"><c>sources.waste_key_invalid</c>: too long, or not fit for an HTTP header.</exception>
    public async Task Handle(ConfigureWasteKey command, CancellationToken ct)
    {
        var key = string.IsNullOrWhiteSpace(command.Key) ? null : command.Key.Trim();
        // It is sent as a header: printable ASCII without spaces only.
        if (key is not null && (key.Length > SourceSettings.MaxWasteKeyLength || !key.All(c => c is > ' ' and <= '~')))
            throw new DomainException("sources.waste_key_invalid");
        var now = clock.UtcNow;
        var settings = await db.SourceSettings.SingleOrDefaultAsync(ct);
        if (settings is null)
        {
            settings = new SourceSettings(null, null, command.UpdatedBy, now);
            db.SourceSettings.Add(settings);
        }
        settings.SetWasteKey(key is null ? null : secrets.Protect(SecretPurposes.WasteKey, key), command.UpdatedBy, now);
        await db.SaveChangesAsync(ct);
    }
}
