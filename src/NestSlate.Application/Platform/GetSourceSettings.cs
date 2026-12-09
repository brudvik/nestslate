using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;

namespace NestSlate.Application.Platform;

/// <summary>The platform's source settings.</summary>
/// <param name="MetContact">The MET contact, or <c>null</c> while weather is off.</param>
public sealed record SourceSettingsView(string? MetContact);

/// <summary>Reads the platform's source settings (NestSlate Admin and the workers).</summary>
public sealed record GetSourceSettings : IQuery<SourceSettingsView>;

/// <summary>Handles <see cref="GetSourceSettings"/>.</summary>
/// <param name="db">The write model.</param>
internal sealed class GetSourceSettingsHandler(INestSlateDb db) : IQueryHandler<GetSourceSettings, SourceSettingsView>
{
    /// <inheritdoc />
    public async Task<SourceSettingsView> Handle(GetSourceSettings query, CancellationToken ct) =>
        new((await db.SourceSettings.AsNoTracking().SingleOrDefaultAsync(ct))?.MetContact);
}
