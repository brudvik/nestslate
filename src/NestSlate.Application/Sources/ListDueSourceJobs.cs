using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Platform;
using NestSlate.Domain.Dashboards;
using NestSlate.Domain.Sources;

namespace NestSlate.Application.Sources;

/// <summary>A fetch the workers should make; exactly one of the optional parts is set.</summary>
/// <param name="Key">The snapshot key.</param>
/// <param name="Weather">The place, for weather.</param>
/// <param name="Url">The decrypted ICS link, for calendar and waste.</param>
/// <param name="Kind">Calendar or waste, for ICS.</param>
/// <param name="PowerArea">The price area, for power prices.</param>
/// <param name="StopPlaceId">The stop, for departures.</param>
public sealed record SourceJob(string Key, WeatherPlace? Weather, string? Url, SourceKind? Kind, string? PowerArea = null, string? StopPlaceId = null);

/// <summary>
/// What is due: data used by a board that an active display shows, or that was saved in Studio during the last day
/// (so Studio's preview fills in while a board is being built), never fetched or past its next fetch time. Nothing
/// else is fetched. Weather is left out while the MET contact is missing, transit while the
/// Entur client name is.
/// </summary>
/// <param name="Max">Most jobs to return.</param>
public sealed record ListDueSourceJobs(int Max) : IQuery<IReadOnlyList<SourceJob>>;

/// <summary>Handles <see cref="ListDueSourceJobs"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="secrets">Decrypts ICS links.</param>
/// <param name="clock">The current time.</param>
internal sealed class ListDueSourceJobsHandler(INestSlateDb db, ISecretProtector secrets, IClock clock) : IQueryHandler<ListDueSourceJobs, IReadOnlyList<SourceJob>>
{
    /// <summary>How long a board saved in Studio is fetched for without being on a screen.</summary>
    private static readonly TimeSpan InStudio = TimeSpan.FromDays(1);

    /// <inheritdoc />
    public async Task<IReadOnlyList<SourceJob>> Handle(ListDueSourceJobs query, CancellationToken ct)
    {
        var shown = await (from b in db.Dashboards.AsNoTracking()
                           join d in db.Devices on b.Id equals d.DashboardId
                           where d.RevokedAtUtc == null
                           select b).Distinct().ToListAsync(ct);
        // Boards in a rotation are on screen too; rotations are JSON, so they are read per board.
        var rotating = (await db.Devices.AsNoTracking().Where(d => d.RevokedAtUtc == null).Select(d => d.Rotation).ToListAsync(ct))
            .SelectMany(r => r).Distinct().Where(id => shown.All(b => b.Id != id)).ToList();
        foreach (var id in rotating)
        {
            if (await db.Dashboards.AsNoTracking().SingleOrDefaultAsync(b => b.Id == id, ct) is { } board) shown.Add(board);
        }
        var since = clock.UtcNow - InStudio;
        var edited = await db.Dashboards.AsNoTracking().Where(b => b.UpdatedAtUtc > since).ToListAsync(ct);
        shown = shown.Concat(edited).DistinctBy(b => b.Id).ToList();
        var settings = await db.SourceSettings.AsNoTracking().SingleOrDefaultAsync(ct);
        var widgets = shown.SelectMany(b => b.Widgets).ToList();

        var jobs = new List<SourceJob>();
        if (settings?.MetContact is not null)
            jobs.AddRange(widgets.Select(WidgetSources.PlaceOf).OfType<WeatherPlace>().DistinctBy(p => p.Key).Select(p => new SourceJob(p.Key, p, null, null)));
        jobs.AddRange(widgets.Select(WidgetSources.PowerAreaOf).OfType<string>().Distinct()
            .Select(a => new SourceJob(WidgetSources.PowerKey(a), null, null, null, PowerArea: a)));
        if (settings?.EnturClientName is not null)
            jobs.AddRange(widgets.Select(WidgetSources.StopOf).OfType<string>().Distinct()
                .Select(s => new SourceJob(WidgetSources.TransitKey(s), null, null, null, StopPlaceId: s)));
        jobs.AddRange(await IcsJobsAsync(shown, ct));

        var now = clock.UtcNow;
        var keys = jobs.Select(j => j.Key).ToList();
        var notDue = (await db.SourceSnapshots.AsNoTracking().Where(s => keys.Contains(s.Key) && s.NextFetchAtUtc > now)
            .Select(s => s.Key).ToListAsync(ct)).ToHashSet();
        return jobs.Where(j => !notDue.Contains(j.Key)).Take(query.Max).ToList();
    }

    private async Task<IEnumerable<SourceJob>> IcsJobsAsync(IReadOnlyList<Dashboard> shown, CancellationToken ct)
    {
        var wanted = shown.SelectMany(b => b.Widgets.SelectMany(w => WidgetSources.SourcesOf(w).Select(s => (b.FamilyId, s.Id))))
            .Distinct().ToList();
        if (wanted.Count == 0) return [];
        // The table is small (a few links per family); filtering in memory avoids Guid list queries the provider cannot translate.
        var sources = (await db.FamilySources.AsNoTracking().ToListAsync(ct)).Where(s => wanted.Contains((s.FamilyId, s.Id)));
        return sources.Select(s => new SourceJob(s.SnapshotKey, null, secrets.Unprotect(SecretPurposes.SourceUrl, s.UrlProtected), s.Kind));
    }
}
