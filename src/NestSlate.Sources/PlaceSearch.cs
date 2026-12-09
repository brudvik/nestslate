using System.Text.Json;

namespace NestSlate.Sources;

/// <summary>A place for the weather widget.</summary>
/// <param name="Name">The place name.</param>
/// <param name="Municipality">Its municipality, to tell places with the same name apart.</param>
/// <param name="Type">What kind of place (town, farm, mountain …), in Norwegian as Kartverket names it.</param>
/// <param name="Latitude">Latitude.</param>
/// <param name="Longitude">Longitude.</param>
public sealed record Place(string Name, string? Municipality, string? Type, double Latitude, double Longitude);

/// <summary>
/// Looks up Norwegian place names in Kartverket's open place-name register (ws.geonorge.no, no key needed), so a family
/// picks «Horten» instead of typing coordinates. Only the search text is sent.
/// </summary>
/// <param name="http">An HTTP client.</param>
public sealed class PlaceSearch(HttpClient http)
{
    /// <summary>Kartverket's search endpoint.</summary>
    public const string Endpoint = "https://ws.geonorge.no/stedsnavn/v1/navn";

    /// <summary>Searches for places.</summary>
    /// <param name="query">What was typed, at least two characters.</param>
    /// <param name="ct">Cancels the search.</param>
    /// <returns>Up to eight places, or none.</returns>
    public async Task<IReadOnlyList<Place>> SearchAsync(string query, CancellationToken ct)
    {
        var text = (query ?? "").Trim();
        if (text.Length < 2) return [];
        var url = $"{Endpoint}?sok={Uri.EscapeDataString(text[..Math.Min(text.Length, 80)])}&fuzzy=true&utkoordsys=4258&treffPerSide=8&side=1";
        try
        {
            using var response = await http.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) throw new SourceException(SourceErrors.Unreachable);
            return Parse(await response.Content.ReadAsStringAsync(ct));
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            throw new SourceException(SourceErrors.Unreachable);
        }
    }

    /// <summary>Reads Kartverket's answer.</summary>
    /// <param name="json">The answer.</param>
    /// <returns>The places that have a position.</returns>
    public static IReadOnlyList<Place> Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("navn", out var names)) return [];
        var places = new List<Place>();
        foreach (var n in names.EnumerateArray())
        {
            if (!n.TryGetProperty("representasjonspunkt", out var point) || !point.TryGetProperty("nord", out var north)
                || !point.TryGetProperty("øst", out var east)) continue;
            var name = n.TryGetProperty("skrivemåte", out var s) ? s.GetString() : null;
            if (string.IsNullOrWhiteSpace(name)) continue;
            var municipality = n.TryGetProperty("kommuner", out var k) && k.GetArrayLength() > 0 && k[0].TryGetProperty("kommunenavn", out var kn)
                ? kn.GetString() : null;
            var type = n.TryGetProperty("navneobjekttype", out var t) ? t.GetString() : null;
            places.Add(new Place(name, municipality, type, north.GetDouble(), east.GetDouble()));
        }
        return places;
    }
}
