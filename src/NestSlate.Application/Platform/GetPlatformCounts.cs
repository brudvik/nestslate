using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;

namespace NestSlate.Application.Platform;

/// <summary>
/// How the installation is used and whether it is healthy, in numbers only. The site administrator runs the
/// installation but never sees inside families, so nothing here names a family, a person, a board or a link.
/// </summary>
/// <param name="Families">Families.</param>
/// <param name="Displays">Connected displays (not revoked).</param>
/// <param name="DisplaysOnline">Connected displays heard from in the last ten minutes.</param>
/// <param name="Boards">Boards.</param>
/// <param name="Sources">Families' calendar and waste links.</param>
/// <param name="SnapshotsFailing">Fetched data whose last fetch failed.</param>
/// <param name="LastFetchUtc">The latest successful fetch of any source, or <c>null</c>; shows whether the workers run.</param>
/// <param name="EmailConfigured">Whether an e-mail server is set.</param>
/// <param name="WeatherEnabled">Whether the MET contact is set.</param>
/// <param name="TransitEnabled">Whether the Entur client name is set.</param>
public sealed record PlatformCounts(int Families, int Displays, int DisplaysOnline, int Boards, int Sources, int SnapshotsFailing,
    DateTime? LastFetchUtc, bool EmailConfigured, bool WeatherEnabled, bool TransitEnabled);

/// <summary>Counts for NestSlate Admin's overview.</summary>
public sealed record GetPlatformCounts : IQuery<PlatformCounts>;

/// <summary>Handles <see cref="GetPlatformCounts"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="clock">The current time.</param>
internal sealed class GetPlatformCountsHandler(INestSlateDb db, IClock clock) : IQueryHandler<GetPlatformCounts, PlatformCounts>
{
    /// <summary>A display counts as online when heard from this recently; displays poll every 30 seconds.</summary>
    private static readonly TimeSpan Online = TimeSpan.FromMinutes(10);

    /// <inheritdoc />
    public async Task<PlatformCounts> Handle(GetPlatformCounts query, CancellationToken ct)
    {
        var since = clock.UtcNow - Online;
        return new PlatformCounts(
            await db.Families.CountAsync(ct),
            await db.Devices.CountAsync(d => d.RevokedAtUtc == null, ct),
            await db.Devices.CountAsync(d => d.RevokedAtUtc == null && d.LastSeenUtc >= since, ct),
            await db.Dashboards.CountAsync(ct),
            await db.FamilySources.CountAsync(ct),
            await db.SourceSnapshots.CountAsync(s => s.Error != null, ct),
            await db.SourceSnapshots.MaxAsync(s => s.FetchedAtUtc, ct),
            await db.EmailSettings.AnyAsync(ct),
            await db.SourceSettings.AnyAsync(s => s.MetContact != null, ct),
            await db.SourceSettings.AnyAsync(s => s.EnturClientName != null, ct));
    }
}
