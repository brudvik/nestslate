using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Platform;
using NestSlate.Domain.Sources;

namespace NestSlate.Application.Sources;

/// <summary>A fetch the workers should make.</summary>
/// <param name="Key">The snapshot key.</param>
/// <param name="Weather">The place, for weather.</param>
/// <param name="Url">The decrypted ICS link, for calendar and waste.</param>
/// <param name="Kind">Calendar or waste, for ICS.</param>
public sealed record SourceJob(string Key, WeatherPlace? Weather, string? Url, SourceKind? Kind);

/// <summary>
/// What is due: data used by a board that an active display shows, never fetched or past its next fetch time.
/// Only what is on a screen is fetched. Weather is left out while the MET contact is missing.
/// </summary>
/// <param name="Max">Most jobs to return.</param>
public sealed record ListDueSourceJobs(int Max) : IQuery<IReadOnlyList<SourceJob>>;

/// <summary>Handles <see cref="ListDueSourceJobs"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="secrets">Decrypts ICS links.</param>
/// <param name="clock">The current time.</param>
internal sealed class ListDueSourceJobsHandler(INestSlateDb db, ISecretProtector secrets, IClock clock) : IQueryHandler<ListDueSourceJobs, IReadOnlyList<SourceJob>>
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<SourceJob>> Handle(ListDueSourceJobs query, CancellationToken ct)
    {
        var shown = await (from b in db.Dashboards.AsNoTracking()
                           join d in db.Devices on b.Id equals d.DashboardId
                           where d.RevokedAtUtc == null
                           select b).Distinct().ToListAsync(ct);
        var weatherOn = await db.SourceSettings.AnyAsync(ct);
        var places = weatherOn ? shown.SelectMany(b => b.Widgets).Select(WidgetSources.PlaceOf).OfType<WeatherPlace>().DistinctBy(p => p.Key).ToList() : [];
        var wanted = shown.SelectMany(b => b.Widgets.Select(w => (Board: b, Source: WidgetSources.SourceOf(w))))
            .Where(x => x.Source is not null).Select(x => (x.Board.FamilyId, x.Source!.Value.Id)).Distinct().ToList();
        // The table is small (a few links per family); filtering in memory avoids Guid list queries the provider cannot translate.
        var sources = (await db.FamilySources.AsNoTracking().ToListAsync(ct)).Where(s => wanted.Contains((s.FamilyId, s.Id))).ToList();

        var now = clock.UtcNow;
        var keys = places.Select(p => p.Key).Concat(sources.Select(s => s.SnapshotKey)).ToList();
        var notDue = (await db.SourceSnapshots.AsNoTracking().Where(s => keys.Contains(s.Key) && s.NextFetchAtUtc > now)
            .Select(s => s.Key).ToListAsync(ct)).ToHashSet();

        var jobs = places.Where(p => !notDue.Contains(p.Key)).Select(p => new SourceJob(p.Key, p, null, null))
            .Concat(sources.Where(s => !notDue.Contains(s.SnapshotKey))
                .Select(s => new SourceJob(s.SnapshotKey, null, secrets.Unprotect(SecretPurposes.SourceUrl, s.UrlProtected), s.Kind)));
        return jobs.Take(query.Max).ToList();
    }
}

/// <summary>Stores the outcome of a fetch: new data, or an error that keeps the last good data.</summary>
/// <param name="Key">The snapshot key.</param>
/// <param name="Data">The data as JSON, or <c>null</c> when the fetch failed.</param>
/// <param name="Error">The error code when it failed.</param>
/// <param name="NextFetchAtUtc">When to fetch again.</param>
public sealed record RecordSourceResult(string Key, string? Data, string? Error, DateTime NextFetchAtUtc) : ICommand;

/// <summary>Handles <see cref="RecordSourceResult"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="clock">The current time.</param>
internal sealed class RecordSourceResultHandler(INestSlateDb db, IClock clock) : ICommandHandler<RecordSourceResult>
{
    /// <inheritdoc />
    public async Task Handle(RecordSourceResult command, CancellationToken ct)
    {
        var snapshot = await db.SourceSnapshots.SingleOrDefaultAsync(s => s.Key == command.Key, ct);
        if (snapshot is null)
        {
            snapshot = new SourceSnapshot(command.Key);
            db.SourceSnapshots.Add(snapshot);
        }
        if (command.Data is not null) snapshot.Store(command.Data, clock.UtcNow, command.NextFetchAtUtc);
        else snapshot.Fail(command.Error ?? "source.failed", command.NextFetchAtUtc);
        await db.SaveChangesAsync(ct);
    }
}
