using System.Text.Json;

namespace NestSlate.Sources;

/// <summary>
/// Fetches a family's ICS link and turns it into the calendar widget's events (the next 14 days) or the waste widget's
/// pickups (the next 60 days). Fetched every 15 minutes for calendars and every 6 hours for waste collection.
/// </summary>
/// <param name="http">An <see cref="HttpClient"/> built on <see cref="SafeHttp.CreateHandler"/>.</param>
public sealed class IcsSource(HttpClient http)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>How often a calendar is fetched.</summary>
    public static readonly TimeSpan CalendarRefresh = TimeSpan.FromMinutes(15);

    /// <summary>How often a waste collection calendar is fetched; municipalities change them rarely.</summary>
    public static readonly TimeSpan WasteRefresh = TimeSpan.FromHours(6);

    /// <summary>Fetches the link and builds the widget's data.</summary>
    /// <param name="url">The decrypted link.</param>
    /// <param name="waste">Waste collection (pickups) rather than a calendar (events).</param>
    /// <param name="nowUtc">The current time.</param>
    /// <param name="timeZone">The family's time zone.</param>
    /// <param name="ct">Cancels the fetch.</param>
    /// <returns>The data as JSON.</returns>
    /// <exception cref="SourceException">The fetch or the calendar failed.</exception>
    public async Task<string> FetchAsync(string url, bool waste, DateTime nowUtc, TimeZoneInfo timeZone, CancellationToken ct)
    {
        var text = await DownloadAsync(url, ct);
        var today = TimeZoneInfo.ConvertTimeToUtc(TimeZoneInfo.ConvertTimeFromUtc(nowUtc, timeZone).Date, timeZone);
        if (waste)
        {
            var pickups = IcsCalendar.Events(text, today, today.AddDays(60), timeZone, 20)
                .Select(e => new { title = e.Title, date = e.Start[..10] });
            return JsonSerializer.Serialize(new { pickups }, Json);
        }
        var events = IcsCalendar.Events(text, nowUtc < today ? nowUtc : today, today.AddDays(14), timeZone, 40);
        return JsonSerializer.Serialize(new { events }, Json);
    }

    private async Task<string> DownloadAsync(string url, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.UserAgent.ParseAdd("NestSlate/1.0");
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!response.IsSuccessStatusCode) throw new SourceException(SafeHttp.ErrorFor(response.StatusCode));
            return await SafeHttp.ReadLimitedAsync(response, ct);
        }
        catch (HttpRequestException e) when (e.InnerException is SourceException inner)
        {
            throw inner;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            throw new SourceException(SourceErrors.Unreachable);
        }
    }
}
