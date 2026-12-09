using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;

namespace NestSlate.Sources;

/// <summary>A stop for the transit widget.</summary>
/// <param name="Id">The national stop id (<c>NSR:StopPlace:…</c>).</param>
/// <param name="Name">The stop's name.</param>
/// <param name="Locality">Its municipality, to tell stops with the same name apart.</param>
/// <param name="Modes">Its transport modes, for example <c>bus</c> or <c>rail</c>.</param>
public sealed record Stop(string Id, string Name, string? Locality, IReadOnlyList<string> Modes);

/// <summary>
/// Entur's open APIs for the whole of Norway: stop search (geocoder) and real-time departures (Journey Planner v3).
/// Entur requires an <c>ET-Client-Name</c> header naming who is behind the requests; it is the one the site
/// administrator set. Departures are fetched every minute while a screen shows them.
/// </summary>
/// <param name="http">An HTTP client.</param>
public sealed class Entur(HttpClient http)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>The geocoder's autocomplete.</summary>
    public const string GeocoderEndpoint = "https://api.entur.io/geocoder/v1/autocomplete";

    /// <summary>Journey Planner v3 (GraphQL).</summary>
    public const string JourneyPlannerEndpoint = "https://api.entur.io/journey-planner/v3/graphql";

    /// <summary>How often departures are fetched.</summary>
    public static readonly TimeSpan Refresh = TimeSpan.FromMinutes(1);

    private const string DeparturesQuery = """
        query($id: String!) { stopPlace(id: $id) { name estimatedCalls(numberOfDepartures: 12, timeRange: 21600) {
          aimedDepartureTime expectedDepartureTime realtime cancellation destinationDisplay { frontText }
          quay { publicCode } serviceJourney { line { publicCode transportMode } } } } }
        """;

    /// <summary>Searches stops by name.</summary>
    /// <param name="query">What was typed, at least two characters.</param>
    /// <param name="clientName">The ET-Client-Name.</param>
    /// <param name="ct">Cancels the search.</param>
    /// <returns>Up to eight stops.</returns>
    /// <exception cref="SourceException">Entur did not answer.</exception>
    public async Task<IReadOnlyList<Stop>> SearchAsync(string query, string clientName, CancellationToken ct)
    {
        var text = (query ?? "").Trim();
        if (text.Length < 2) return [];
        using var request = new HttpRequestMessage(HttpMethod.Get,
            $"{GeocoderEndpoint}?text={Uri.EscapeDataString(text[..Math.Min(text.Length, 80)])}&layers=venue&size=8&lang=no");
        request.Headers.TryAddWithoutValidation("ET-Client-Name", clientName);
        return ParseStops(await SendAsync(request, ct));
    }

    /// <summary>Fetches the next departures from a stop.</summary>
    /// <param name="stopPlaceId">The stop.</param>
    /// <param name="clientName">The ET-Client-Name.</param>
    /// <param name="ct">Cancels the fetch.</param>
    /// <returns>The data as JSON.</returns>
    /// <exception cref="SourceException">Entur did not answer, or the stop is unknown.</exception>
    public async Task<string> DeparturesAsync(string stopPlaceId, string clientName, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, JourneyPlannerEndpoint)
        {
            Content = JsonContent.Create(new { query = DeparturesQuery, variables = new { id = stopPlaceId } }),
        };
        request.Headers.TryAddWithoutValidation("ET-Client-Name", clientName);
        return SummarizeDepartures(await SendAsync(request, ct));
    }

    /// <summary>Reads the geocoder's answer.</summary>
    /// <param name="json">The answer.</param>
    /// <returns>The stops.</returns>
    public static IReadOnlyList<Stop> ParseStops(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("features", out var features)) return [];
        return features.EnumerateArray().Select(f => f.GetProperty("properties"))
            .Where(p => p.TryGetProperty("id", out var id) && id.GetString()?.StartsWith("NSR:StopPlace:", StringComparison.Ordinal) == true)
            .Select(p => new Stop(p.GetProperty("id").GetString()!, p.GetProperty("name").GetString() ?? "",
                p.TryGetProperty("locality", out var l) ? l.GetString() : null,
                p.TryGetProperty("category", out var c) && c.ValueKind == JsonValueKind.Array ? [.. c.EnumerateArray().Select(x => x.GetString() ?? "")] : []))
            .DistinctBy(s => s.Id).ToList();
    }

    /// <summary>Turns Journey Planner's answer into what the widget shows.</summary>
    /// <param name="json">The answer.</param>
    /// <returns>The data as JSON: the stop's name and its departures.</returns>
    /// <exception cref="SourceException"><see cref="SourceErrors.NotFound"/> for an unknown stop.</exception>
    public static string SummarizeDepartures(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var stop = doc.RootElement.GetProperty("data").GetProperty("stopPlace");
        if (stop.ValueKind == JsonValueKind.Null) throw new SourceException(SourceErrors.NotFound);
        var departures = stop.GetProperty("estimatedCalls").EnumerateArray().Select(c =>
        {
            var line = c.GetProperty("serviceJourney").GetProperty("line");
            return new
            {
                line = line.GetProperty("publicCode").GetString(),
                mode = line.GetProperty("transportMode").GetString(),
                destination = c.GetProperty("destinationDisplay").GetProperty("frontText").GetString(),
                aimed = Iso(c.GetProperty("aimedDepartureTime")),
                expected = Iso(c.GetProperty("expectedDepartureTime")),
                realtime = c.GetProperty("realtime").GetBoolean(),
                cancelled = c.GetProperty("cancellation").GetBoolean(),
                platform = c.TryGetProperty("quay", out var q) && q.ValueKind == JsonValueKind.Object && q.TryGetProperty("publicCode", out var pc) ? pc.GetString() : null,
            };
        }).OrderBy(d => d.expected, StringComparer.Ordinal);
        return JsonSerializer.Serialize(new { stop = stop.GetProperty("name").GetString(), departures }, Json);
    }

    private async Task<string> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        try
        {
            using var response = await http.SendAsync(request, ct);
            if (response.StatusCode is System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.TooManyRequests)
                throw new SourceException(SourceErrors.TransitRefused);
            if (!response.IsSuccessStatusCode) throw new SourceException(SourceErrors.Unreachable);
            return await response.Content.ReadAsStringAsync(ct);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            throw new SourceException(SourceErrors.Unreachable);
        }
    }

    private static string Iso(JsonElement time) =>
        time.GetDateTimeOffset().UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
}
