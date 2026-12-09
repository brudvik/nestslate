using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Domain.Platform;

namespace NestSlate.Application.Platform;

/// <summary>The site administrator sets the contact MET Norway gets with every weather request.</summary>
/// <param name="MetContact">E-mail address or http(s) address of whoever runs this installation.</param>
/// <param name="UpdatedBy">The site administrator.</param>
public sealed record ConfigureSources(string MetContact, Guid UpdatedBy) : ICommand;

/// <summary>Handles <see cref="ConfigureSources"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="clock">The current time.</param>
internal sealed class ConfigureSourcesHandler(INestSlateDb db, IClock clock) : ICommandHandler<ConfigureSources>
{
    /// <inheritdoc />
    public async Task Handle(ConfigureSources command, CancellationToken ct)
    {
        var settings = await db.SourceSettings.SingleOrDefaultAsync(ct);
        if (settings is null) db.SourceSettings.Add(new SourceSettings(command.MetContact, command.UpdatedBy, clock.UtcNow));
        else settings.Configure(command.MetContact, command.UpdatedBy, clock.UtcNow);
        await db.SaveChangesAsync(ct);
    }
}
