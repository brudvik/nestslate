using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace NestSlate.Sources;

/// <summary>
/// Reads MET Norway's Sunrise 3.0 answer into what the weather widget shows: today's sunrise and sunset in UTC, or,
/// north of the Arctic Circle in winter and summer, that the sun stays down (<c>polar: "night"</c>) or up
/// (<c>polar: "day"</c>) all day, judged from the sun's height at solar noon.
/// </summary>
public static class MetSun
{
    /// <summary>MET's sun endpoint.</summary>
    public const string Endpoint = "https://api.met.no/weatherapi/sunrise/3.0/sun";

    /// <summary>The address to ask for a place and day.</summary>
    /// <param name="latitude">Latitude.</param>
    /// <param name="longitude">Longitude.</param>
    /// <param name="date">The local date.</param>
    /// <param name="offset">The local UTC offset that day.</param>
    /// <returns>The URL.</returns>
    public static string Url(double latitude, double longitude, DateOnly date, TimeSpan offset)
    {
        var sign = offset < TimeSpan.Zero ? "-" : "+";
        var span = offset.Duration();
        return string.Create(CultureInfo.InvariantCulture,
            $"{Endpoint}?lat={latitude:F2}&lon={longitude:F2}&date={date:yyyy-MM-dd}&offset={sign}{span.Hours:00}:{span.Minutes:00}");
    }

    /// <summary>Today's sun as the widget reads it.</summary>
    /// <param name="metJson">The answer from MET.</param>
    /// <returns><c>{ rise, set }</c> in UTC, or <c>{ polar }</c>; <c>null</c> when the answer cannot be read.</returns>
    public static JsonObject? Read(string metJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(metJson);
            var p = doc.RootElement.GetProperty("properties");
            var rise = Time(p, "sunrise");
            var set = Time(p, "sunset");
            if (rise is not null || set is not null) return new JsonObject { ["rise"] = rise, ["set"] = set };
            var noon = p.TryGetProperty("solarnoon", out var n) && n.TryGetProperty("disc_centre_elevation", out var el) ? el.GetDouble() : (double?)null;
            return noon is null ? null : new JsonObject { ["polar"] = noon > 0 ? "day" : "night" };
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }

    private static string? Time(JsonElement properties, string name) =>
        properties.TryGetProperty(name, out var e) && e.ValueKind == JsonValueKind.Object && e.TryGetProperty("time", out var t)
            && t.ValueKind == JsonValueKind.String
            ? DateTimeOffset.Parse(t.GetString()!, CultureInfo.InvariantCulture).UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture)
            : null;
}
