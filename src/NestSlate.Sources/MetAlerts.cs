using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace NestSlate.Sources;

/// <summary>
/// Weather warnings (farevarsler) from MET's MetAlerts for a point. Only warnings for land that are in force or coming
/// are kept, the most serious first; the screen names the kind of warning in its own language from <c>event</c>.
/// </summary>
public static class MetAlerts
{
    /// <summary>MetAlerts 2.0, current warnings.</summary>
    public const string Endpoint = "https://api.met.no/weatherapi/metalerts/2.0/current.json";

    /// <summary>At most this many warnings are passed on; more would not fit on the widget.</summary>
    public const int Max = 3;

    /// <summary>The address for a point.</summary>
    /// <param name="latitude">Latitude.</param>
    /// <param name="longitude">Longitude.</param>
    /// <returns>The address.</returns>
    public static string Url(double latitude, double longitude) =>
        string.Create(CultureInfo.InvariantCulture, $"{Endpoint}?lat={latitude:F2}&lon={longitude:F2}");

    /// <summary>Reads the warnings that matter now.</summary>
    /// <param name="json">MetAlerts' GeoJSON.</param>
    /// <param name="nowUtc">The current time; warnings that have ended are left out.</param>
    /// <returns><c>[{ event, color, endsUtc }]</c>: <c>color</c> is <c>yellow</c>, <c>orange</c> or <c>red</c>.</returns>
    public static JsonArray Read(string json, DateTime nowUtc)
    {
        using var doc = JsonDocument.Parse(json);
        var result = new JsonArray();
        if (!doc.RootElement.TryGetProperty("features", out var features) || features.ValueKind != JsonValueKind.Array) return result;
        var alerts = features.EnumerateArray()
            .Select(f => f.TryGetProperty("properties", out var p) ? p : default)
            .Where(p => p.ValueKind == JsonValueKind.Object && Text(p, "geographicDomain") == "land" && Text(p, "status") is null or "Actual")
            .Select(p => (Event: Text(p, "event") ?? "", Color: (Text(p, "riskMatrixColor") ?? "").ToLowerInvariant(),
                Ends: DateTime.TryParse(Text(p, "eventEndingTime"), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var e) ? e : (DateTime?)null))
            .Where(a => a.Event.Length > 0 && a.Color is "yellow" or "orange" or "red" && (a.Ends is null || a.Ends > nowUtc))
            .DistinctBy(a => (a.Event, a.Color))
            .OrderByDescending(a => a.Color switch { "red" => 3, "orange" => 2, _ => 1 }).ThenBy(a => a.Ends)
            .Take(Max);
        foreach (var a in alerts)
        {
            result.Add(new JsonObject
            {
                ["event"] = a.Event,
                ["color"] = a.Color,
                ["endsUtc"] = a.Ends?.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
            });
        }
        return result;
    }

    private static string? Text(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
