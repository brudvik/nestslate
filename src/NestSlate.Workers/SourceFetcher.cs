using NestSlate.Application.Sources;
using NestSlate.Domain.Sources;
using NestSlate.Sources;

namespace NestSlate.Workers;

/// <summary>
/// Runs one source job and turns the outcome into a result to store: data and the next fetch time, or an error code
/// and when to try again. Never logs links: private calendar links are secrets.
/// </summary>
/// <param name="ics">Fetches ICS links.</param>
/// <param name="weather">Fetches MET forecasts.</param>
/// <param name="time">The current time.</param>
/// <param name="logger">Logs keys and error codes only.</param>
public sealed class SourceFetcher(IcsSource ics, MetWeatherSource weather, TimeProvider time, ILogger<SourceFetcher> logger)
{
    /// <summary>
    /// Days and floating times are read in Norwegian time for now: snapshots are shared across families, and every
    /// family so far is in Norway. Per-family time zones come with families outside it.
    /// </summary>
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Oslo");

    /// <summary>Fetches one job.</summary>
    /// <param name="job">What to fetch.</param>
    /// <param name="metContact">The MET contact, or <c>null</c>.</param>
    /// <param name="ct">Cancels the fetch.</param>
    /// <returns>The result to store.</returns>
    public async Task<RecordSourceResult> FetchAsync(SourceJob job, string? metContact, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        try
        {
            if (job.Weather is { } place)
            {
                if (metContact is null) return new RecordSourceResult(job.Key, null, "weather_off", now.AddMinutes(15));
                var (data, next) = await weather.FetchAsync(place.Latitude, place.Longitude, metContact, now, Zone, ct);
                return new RecordSourceResult(job.Key, data, null, next);
            }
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
