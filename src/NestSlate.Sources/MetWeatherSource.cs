using System.Globalization;
using System.Net;

namespace NestSlate.Sources;

/// <summary>
/// Fetches the weather for a place from MET Norway (api.met.no, Locationforecast 2.0). MET's terms require a
/// User-Agent naming the application and a contact; the contact is the one the site administrator set. The next fetch
/// follows MET's <c>Expires</c> header (at least 10 minutes, about 30 normally).
/// </summary>
/// <param name="http">An HTTP client.</param>
public sealed class MetWeatherSource(HttpClient http)
{
    /// <summary>MET's forecast endpoint.</summary>
    public const string Endpoint = "https://api.met.no/weatherapi/locationforecast/2.0/compact";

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
            return (MetForecast.Summarize(body, nowUtc, timeZone), next);
        }
    }

    /// <summary>The User-Agent MET asks for: application, version and contact.</summary>
    /// <param name="contact">The operator's e-mail or web address.</param>
    /// <returns>The header value.</returns>
    public static string UserAgent(string contact) => $"NestSlate/1.0 ({contact})";
}
