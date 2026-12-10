using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;

namespace NestSlate.Sources;

/// <summary>
/// Fetches the weather for a place from MET Norway (api.met.no, Locationforecast 2.0). MET's terms require a
/// User-Agent naming the application and a contact; the contact is the one the site administrator set. The next fetch
/// follows MET's <c>Expires</c> header (at least 10 minutes, about 30 normally). Today's sunrise and sunset come from
/// MET's Sunrise 3.0 and are kept per place and day, so they cost one call a day; if that call fails the weather is
/// still stored, without the sun.
/// </summary>
/// <param name="http">An HTTP client.</param>
public sealed class MetWeatherSource(HttpClient http)
{
    /// <summary>MET's forecast endpoint.</summary>
    public const string Endpoint = "https://api.met.no/weatherapi/locationforecast/2.0/compact";

    private readonly ConcurrentDictionary<string, JsonObject> sunByPlaceAndDay = new();

    /// <summary>Fetches and summarises the forecast.</summary>
    /// <param name="latitude">Latitude.</param>
    /// <param name="longitude">Longitude.</param>
    /// <param name="contact">The operator's contact for the User-Agent.</param>
    /// <param name="nowUtc">The current time.</param>
    /// <param name="timeZone">Time zone for days.</param>
    /// <param name="ct">Cancels the fetch.</param>
    /// <returns>The data as JSON and when to fetch again.</returns>
    /// <exception cref="SourceException">The fetch failed.</exception>
    public async Task<(string Data, DateTime NextFetchAtUtc)> FetchAsync(double latitude, double longitude, string contact, DateTime nowUtc,
        TimeZoneInfo timeZone, CancellationToken ct)
    {
        var url = string.Create(CultureInfo.InvariantCulture, $"{Endpoint}?lat={latitude:F2}&lon={longitude:F2}");
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.TryAddWithoutValidation("User-Agent", UserAgent(contact));
        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, ct);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            throw new SourceException(SourceErrors.Unreachable);
        }
        using (response)
        {
            if (response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests) throw new SourceException(SourceErrors.WeatherRefused);
            if (!response.IsSuccessStatusCode) throw new SourceException(SourceErrors.Unreachable);
            var body = await response.Content.ReadAsStringAsync(ct);
            var expires = response.Content.Headers.Expires?.UtcDateTime ?? nowUtc.AddMinutes(30);
            var next = expires < nowUtc.AddMinutes(10) ? nowUtc.AddMinutes(10) : expires;
            var node = JsonNode.Parse(MetForecast.Summarize(body, nowUtc, timeZone))!.AsObject();
            if (await SunAsync(latitude, longitude, contact, nowUtc, timeZone, ct) is { } sun) node["sun"] = sun.DeepClone();
            // Warnings and air quality are extras: without them the weather is still worth showing.
            if (await ExtraAsync(MetAlerts.Url(latitude, longitude), contact, ct) is { } alerts) node["alerts"] = MetAlerts.Read(alerts, nowUtc);
            if (await ExtraAsync(MetAirQuality.Url(latitude, longitude), contact, ct) is { } air && MetAirQuality.Read(air, nowUtc) is { } quality)
                node["air"] = quality;
            return (node.ToJsonString(), next);
        }
    }

    /// <summary>Today's sun at the place, from memory or from MET; <c>null</c> when MET cannot tell.</summary>
    private async Task<JsonObject?> SunAsync(double latitude, double longitude, string contact, DateTime nowUtc, TimeZoneInfo timeZone,
        CancellationToken ct)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, timeZone);
        var date = DateOnly.FromDateTime(local);
        var url = MetSun.Url(latitude, longitude, date, timeZone.GetUtcOffset(nowUtc));
        if (sunByPlaceAndDay.TryGetValue(url, out var known)) return known;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.TryAddWithoutValidation("User-Agent", UserAgent(contact));
            using var response = await http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode) return null;
            var sun = MetSun.Read(await response.Content.ReadAsStringAsync(ct));
            if (sun is null) return null;
            // Only today's entries are useful; dropping the rest keeps the memory small.
            foreach (var old in sunByPlaceAndDay.Keys.Where(k => !k.Contains($"date={date:yyyy-MM-dd}", StringComparison.Ordinal))) sunByPlaceAndDay.TryRemove(old, out _);
            sunByPlaceAndDay[url] = sun;
            return sun;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            return null;
        }
    }

    // Fetches an extra; any failure gives null, so the weather is still shown.
    private async Task<string?> ExtraAsync(string url, string contact, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.TryAddWithoutValidation("User-Agent", UserAgent(contact));
            using var response = await http.SendAsync(request, ct);
            return response.IsSuccessStatusCode ? await response.Content.ReadAsStringAsync(ct) : null;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            return null;
        }
    }

    /// <summary>The User-Agent MET asks for: application, version and contact.</summary>
    /// <param name="contact">The operator's e-mail or web address.</param>
    /// <returns>The header value.</returns>
    public static string UserAgent(string contact) => $"NestSlate/1.0 ({contact})";
}
