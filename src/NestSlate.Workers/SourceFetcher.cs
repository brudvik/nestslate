using NestSlate.Application.Platform;
using NestSlate.Application.Sources;
using NestSlate.Domain.Sources;
using NestSlate.Sources;

namespace NestSlate.Workers;

/// <summary>
/// Runs one source job and turns the outcome into a result to store: data and the next fetch time, or an error code
/// and when to try again. Never logs links: private calendar links are secrets.
/// </summary>
/// <param name="ics">Fetches ICS links.</param>
/// <param name="feeds">Fetches news feeds.</param>
/// <param name="weather">Fetches MET forecasts.</param>
/// <param name="power">Fetches power prices.</param>
/// <param name="entur">Fetches departures.</param>
/// <param name="wasteCalendar">Fetches Min Renovasjon pickups with the site administrator's key.</param>
/// <param name="time">The current time.</param>
/// <param name="logger">Logs keys and error codes only.</param>
public sealed class SourceFetcher(IcsSource ics, FeedSource feeds, MetWeatherSource weather, PowerPriceSource power, Entur entur, MinRenovasjon wasteCalendar,
    TimeProvider time,
    ILogger<SourceFetcher> logger)
{
    /// <summary>
    /// Days and floating times are read in Norwegian time for now: snapshots are shared across families, and every
    /// family so far is in Norway. Per-family time zones come with families outside it.
    /// </summary>
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Oslo");

    /// <summary>Fetches one job.</summary>
    /// <param name="job">What to fetch.</param>
    /// <param name="settings">The MET contact and Entur client name.</param>
    /// <param name="wasteKey">The site administrator's Min Renovasjon key, or <c>null</c>.</param>
    /// <param name="ct">Cancels the fetch.</param>
    /// <returns>The result to store.</returns>
    public async Task<RecordSourceResult> FetchAsync(SourceJob job, SourceSettingsView settings, string? wasteKey, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        try
        {
            if (job.Weather is { } place)
            {
                if (settings.MetContact is null) return new RecordSourceResult(job.Key, null, "weather_off", now.AddMinutes(15));
                var (data, next) = await weather.FetchAsync(place.Latitude, place.Longitude, settings.MetContact, now, Zone, ct);
                return new RecordSourceResult(job.Key, data, null, next);
            }
            if (job.PowerArea is { } area)
            {
                var (data, next) = await power.FetchAsync(area, now, Zone, ct);
                return new RecordSourceResult(job.Key, data, null, next);
            }
            if (job.StopPlaceId is { } stop)
            {
                if (settings.EnturClientName is null) return new RecordSourceResult(job.Key, null, "transit_off", now.AddMinutes(15));
                return new RecordSourceResult(job.Key, await entur.DeparturesAsync(stop, settings.EnturClientName, ct), null, now + Entur.Refresh);
            }
            if (job.Kind == SourceKind.Waste && WasteAddress.FromUrl(job.Url!) is { } address)
            {
                if (wasteKey is null) return new RecordSourceResult(job.Key, null, SourceErrors.WasteOff, now.AddMinutes(15));
                var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(now, Zone));
                var pickups = await wasteCalendar.FetchAsync(address.CalendarUrl, new Uri(WasteAddress.ApiBase + "fraksjoner/"),
                    address.Municipality, wasteKey, today, ct);
                return new RecordSourceResult(job.Key, pickups, null, now + MinRenovasjon.Refresh);
            }
            if (job.Kind == SourceKind.Feed) return new RecordSourceResult(job.Key, await feeds.FetchAsync(job.Url!, ct), null, now + FeedSource.Refresh);
            var waste = job.Kind == SourceKind.Waste;
            var body = await ics.FetchAsync(job.Url!, waste, now, Zone, ct);
            return new RecordSourceResult(job.Key, body, null, now + (waste ? IcsSource.WasteRefresh : IcsSource.CalendarRefresh));
        }
        catch (SourceException e)
        {
            logger.LogWarning("Fetching {Key} failed: {Code}", job.Key, e.Code);
            // Refusals and bad links will not fix themselves in minutes; network trouble might.
            var retry = e.Code is SourceErrors.Unreachable ? TimeSpan.FromMinutes(10) : TimeSpan.FromHours(1);
            return new RecordSourceResult(job.Key, null, e.Code, now + retry);
        }
    }
}
