using System.Globalization;
using System.Net;
using System.Text.Json;

namespace NestSlate.Sources;

/// <summary>
/// Pickup dates from Min Renovasjon (Norkart). Norkart has no open API: every call needs a key that the site
/// administrator gets from Norkart and enters in Admin. NestSlate never ships a key of its own. The answer is turned
/// into the same <c>{ pickups: [{ title, date }] }</c> as an ICS waste calendar, so the widget does not know the difference.
/// </summary>
/// <param name="http">A client for Norkart.</param>
public sealed class MinRenovasjon(HttpClient http)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Pickup dates change seldom; twice a day is plenty and spares Norkart.</summary>
    public static readonly TimeSpan Refresh = TimeSpan.FromHours(12);

    /// <summary>Fetches an address's coming pickups with the fractions' names.</summary>
    /// <param name="calendarUrl">The address's calendar (<c>…/tommekalender/?kommunenr=…</c>).</param>
    /// <param name="fractionsUrl">The list of fractions (<c>…/fraksjoner/</c>).</param>
    /// <param name="municipality">Kommunenummer, also sent as a header.</param>
    /// <param name="key">The site administrator's key.</param>
    /// <param name="today">Today's date where the family lives; older dates are left out.</param>
    /// <param name="ct">Cancellation.</param>
    /// <returns>The pickups as JSON.</returns>
    /// <exception cref="SourceException">Unreachable, refused (wrong key) or not found (address unknown to Min Renovasjon).</exception>
    public async Task<string> FetchAsync(Uri calendarUrl, Uri fractionsUrl, string municipality, string key, DateOnly today, CancellationToken ct)
    {
        var calendar = await GetAsync(calendarUrl, municipality, key, ct);
        var fractions = await GetAsync(fractionsUrl, municipality, key, ct);
        return Summarize(calendar, fractions, today);
    }

    /// <summary>Turns Norkart's calendar and fraction list into pickups, soonest first, at most 20, within 60 days.</summary>
    /// <param name="calendarJson"><c>[{ "FraksjonId": 1, "Tommedatoer": ["2026-12-14T00:00:00"] }]</c>.</param>
    /// <param name="fractionsJson"><c>[{ "Id": 1, "Navn": "Restavfall" }]</c>.</param>
    /// <param name="today">The first date to include.</param>
    /// <returns>The pickups as JSON.</returns>
    /// <exception cref="SourceException"><see cref="SourceErrors.NotFound"/> when the calendar is not a list (unknown address).</exception>
    public static string Summarize(string calendarJson, string fractionsJson, DateOnly today)
    {
        using var calendar = JsonDocument.Parse(calendarJson);
        using var fractions = JsonDocument.Parse(fractionsJson);
        if (calendar.RootElement.ValueKind != JsonValueKind.Array) throw new SourceException(SourceErrors.NotFound);
        var names = fractions.RootElement.ValueKind != JsonValueKind.Array ? new Dictionary<int, string>()
            : fractions.RootElement.EnumerateArray()
                .Where(f => f.TryGetProperty("Id", out var id) && id.ValueKind == JsonValueKind.Number)
                .GroupBy(f => f.GetProperty("Id").GetInt32())
                .ToDictionary(g => g.Key, g => g.First().TryGetProperty("Navn", out var n) ? n.GetString() ?? "" : "");
        var last = today.AddDays(60);
        var pickups = calendar.RootElement.EnumerateArray()
            .Where(e => e.TryGetProperty("FraksjonId", out var id) && id.ValueKind == JsonValueKind.Number
                && e.TryGetProperty("Tommedatoer", out var dates) && dates.ValueKind == JsonValueKind.Array)
            .SelectMany(e => e.GetProperty("Tommedatoer").EnumerateArray()
                .Select(d => DateOnly.TryParse((d.GetString() ?? "")[..Math.Min(10, (d.GetString() ?? "").Length)], CultureInfo.InvariantCulture, out var day)
                    ? day : (DateOnly?)null)
                .OfType<DateOnly>()
                .Select(day => (title: names.GetValueOrDefault(e.GetProperty("FraksjonId").GetInt32(), ""), day)))
            .Where(p => p.day >= today && p.day <= last && p.title.Length > 0)
            .Distinct().OrderBy(p => p.day).ThenBy(p => p.title, StringComparer.Ordinal).Take(20)
            .Select(p => new { title = p.title, date = p.day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) });
        return JsonSerializer.Serialize(new { pickups }, Json);
    }

    private async Task<string> GetAsync(Uri url, string municipality, string key, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.TryAddWithoutValidation("RenovasjonAppKey", key);
            request.Headers.TryAddWithoutValidation("Kommunenr", municipality);
            using var response = await http.SendAsync(request, ct);
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden) throw new SourceException(SourceErrors.WasteRefused);
            if (!response.IsSuccessStatusCode) throw new SourceException(SafeHttp.ErrorFor(response.StatusCode));
            return await SafeHttp.ReadLimitedAsync(response, ct);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            throw new SourceException(SourceErrors.Unreachable);
        }
        catch (JsonException)
        {
            throw new SourceException(SourceErrors.NotFound);
        }
    }
}
