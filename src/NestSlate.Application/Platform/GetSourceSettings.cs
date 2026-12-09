using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;

namespace NestSlate.Application.Platform;

/// <summary>The platform's source settings.</summary>
/// <param name="MetContact">The MET contact, or <c>null</c> while weather is off.</param>
/// <param name="EnturClientName">The Entur client name, or <c>null</c> while transit is off.</param>
public sealed record SourceSettingsView(string? MetContact, string? EnturClientName);

/// <summary>Reads the platform's source settings (NestSlate Admin and the workers).</summary>
public sealed record GetSourceSettings : IQuery<SourceSettingsView>;

/// <summary>Handles <see cref="GetSourceSettings"/>.</summary>
/// <param name="db">The write model.</param>
internal sealed class GetSourceSettingsHandler(INestSlateDb db) : IQueryHandler<GetSourceSettings, SourceSettingsView>
{
    /// <inheritdoc />
    public async Task<SourceSettingsView> Handle(GetSourceSettings query, CancellationToken ct)
    {
        var s = await db.SourceSettings.AsNoTracking().SingleOrDefaultAsync(ct);
        return new(s?.MetContact, s?.EnturClientName);
    }
}
