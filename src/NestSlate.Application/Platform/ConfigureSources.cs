using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Domain.Platform;

namespace NestSlate.Application.Platform;

/// <summary>The site administrator sets who MET Norway and Entur are told is behind the requests; empty turns one off.</summary>
/// <param name="MetContact">E-mail address or http(s) address of whoever runs this installation, or empty.</param>
/// <param name="EnturClientName">Entur client name (<c>company-application</c>), or empty.</param>
/// <param name="UpdatedBy">The site administrator.</param>
public sealed record ConfigureSources(string? MetContact, string? EnturClientName, Guid UpdatedBy) : ICommand;

/// <summary>Handles <see cref="ConfigureSources"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="clock">The current time.</param>
internal sealed class ConfigureSourcesHandler(INestSlateDb db, IClock clock) : ICommandHandler<ConfigureSources>
{
    /// <inheritdoc />
    public async Task Handle(ConfigureSources command, CancellationToken ct)
    {
        var settings = await db.SourceSettings.SingleOrDefaultAsync(ct);
        if (settings is null) db.SourceSettings.Add(new SourceSettings(command.MetContact, command.EnturClientName, command.UpdatedBy, clock.UtcNow));
        else settings.Configure(command.MetContact, command.EnturClientName, command.UpdatedBy, clock.UtcNow);
        await db.SaveChangesAsync(ct);
    }
}
