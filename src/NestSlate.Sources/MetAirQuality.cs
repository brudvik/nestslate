using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace NestSlate.Sources;

/// <summary>
/// Air quality from MET's forecast for Norway. The hourly index (AQI) is turned into the four classes used by
/// luftkvalitet.info, for now and for the worst hour of the next twelve.
/// </summary>
public static class MetAirQuality
{
    /// <summary>The air quality forecast.</summary>
    public const string Endpoint = "https://api.met.no/weatherapi/airqualityforecast/0.1/";

    /// <summary>The address for a point.</summary>
    /// <param name="latitude">Latitude.</param>
    /// <param name="longitude">Longitude.</param>
    /// <returns>The address.</returns>
    public static string Url(double latitude, double longitude) =>
        string.Create(CultureInfo.InvariantCulture, $"{Endpoint}?lat={latitude:F2}&lon={longitude:F2}");

    /// <summary>The class of an index: under 2 low, under 3 moderate, under 4 high, else very high.</summary>
    /// <param name="aqi">MET's air quality index.</param>
    /// <returns><c>low</c>, <c>moderate</c>, <c>high</c> or <c>veryHigh</c>.</returns>
    public static string Level(double aqi) => aqi switch { < 2 => "low", < 3 => "moderate", < 4 => "high", _ => "veryHigh" };

    /// <summary>Reads now and the worst of the next twelve hours.</summary>
    /// <param name="json">MET's answer.</param>
    /// <param name="nowUtc">The current time.</param>
    /// <returns><c>{ now, peak, peakUtc }</c>, or <c>null</c> when the answer has no hours ahead.</returns>
    public static JsonObject? Read(string json, DateTime nowUtc)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("data", out var data) || !data.TryGetProperty("time", out var times)
            || times.ValueKind != JsonValueKind.Array) return null;
        var hours = times.EnumerateArray()
            .Select(t => (From: DateTime.TryParse(t.TryGetProperty("from", out var f) ? f.GetString() : null, CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal, out var at) ? at : DateTime.MinValue,
                Aqi: t.TryGetProperty("variables", out var v) && v.TryGetProperty("AQI", out var a) && a.TryGetProperty("value", out var x)
                    && x.ValueKind == JsonValueKind.Number ? x.GetDouble() : double.NaN))
            .Where(h => h.From > DateTime.MinValue && !double.IsNaN(h.Aqi) && h.From > nowUtc.AddHours(-1) && h.From <= nowUtc.AddHours(12))
            .OrderBy(h => h.From).ToList();
        if (hours.Count == 0) return null;
        var peak = hours.MaxBy(h => h.Aqi);
        return new JsonObject
        {
            ["now"] = Level(hours[0].Aqi),
            ["peak"] = Level(peak.Aqi),
            ["peakUtc"] = peak.From.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
        };
    }
}
