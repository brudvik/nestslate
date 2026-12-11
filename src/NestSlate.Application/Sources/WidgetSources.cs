using System.Globalization;
using System.Text.Json;
using NestSlate.Domain.Dashboards;
using NestSlate.Domain.Sources;

namespace NestSlate.Application.Sources;

/// <summary>A place for the weather widget, rounded so nearby boards share one snapshot (and one call to MET).</summary>
/// <param name="Latitude">Latitude, two decimals (about one kilometre).</param>
/// <param name="Longitude">Longitude, two decimals.</param>
public sealed record WeatherPlace(double Latitude, double Longitude)
{
    /// <summary>The snapshot key.</summary>
    public string Key => string.Create(CultureInfo.InvariantCulture, $"weather:{Latitude:F2},{Longitude:F2}");
}

/// <summary>
/// Reads which data a widget needs from its settings: the weather widget a place (<c>latitude</c>, <c>longitude</c>),
/// the calendar widget up to five family sources (<c>sourceIds</c>), the waste widget one (<c>sourceId</c>), the power widget a price area (<c>area</c>,
/// NO1–NO5) and the transit widget a stop (<c>stopPlaceId</c>, <c>NSR:StopPlace:…</c>).
/// </summary>
public static partial class WidgetSources
{
    /// <summary>The power price areas.</summary>
    public static readonly IReadOnlySet<string> PowerAreas = new HashSet<string> { "NO1", "NO2", "NO3", "NO4", "NO5" };

    /// <summary>The price area in a power widget's settings.</summary>
    /// <param name="widget">The widget.</param>
    /// <returns>The area, or <c>null</c>.</returns>
    public static string? PowerAreaOf(WidgetPlacement widget) =>
        widget.Kind == "power" && Text(widget, "area") is { } area && PowerAreas.Contains(area) ? area : null;

    /// <summary>The stop in a transit widget's settings.</summary>
    /// <param name="widget">The widget.</param>
    /// <returns>The national stop id, or <c>null</c>.</returns>
    public static string? StopOf(WidgetPlacement widget) =>
        widget.Kind == "transit" && Text(widget, "stopPlaceId") is { } id && StopPlaceId().IsMatch(id) ? id : null;

    /// <summary>The snapshot key for a power area.</summary>
    /// <param name="area">The area.</param>
    /// <returns>The key.</returns>
    public static string PowerKey(string area) => $"power:{area}";

    /// <summary>The snapshot key for a stop.</summary>
    /// <param name="stopPlaceId">The stop.</param>
    /// <returns>The key.</returns>
    public static string TransitKey(string stopPlaceId) => $"transit:{stopPlaceId}";

    private static string? Text(WidgetPlacement widget, string name)
    {
        using var doc = JsonDocument.Parse(widget.Settings);
        return doc.RootElement.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"^NSR:StopPlace:\d{1,12}$")]
    private static partial System.Text.RegularExpressions.Regex StopPlaceId();

    /// <summary>The weather place in a weather widget's settings.</summary>
    /// <param name="widget">The widget.</param>
    /// <returns>The place, or <c>null</c> when none is chosen or the numbers are out of range.</returns>
    public static WeatherPlace? PlaceOf(WidgetPlacement widget)
    {
        if (widget.Kind != "weather") return null;
        using var doc = JsonDocument.Parse(widget.Settings);
        var s = doc.RootElement;
        if (!s.TryGetProperty("latitude", out var lat) || !s.TryGetProperty("longitude", out var lon)
            || lat.ValueKind != JsonValueKind.Number || lon.ValueKind != JsonValueKind.Number) return null;
        var (la, lo) = (Math.Round(lat.GetDouble(), 2), Math.Round(lon.GetDouble(), 2));
        return la is >= -90 and <= 90 && lo is >= -180 and <= 180 ? new WeatherPlace(la, lo) : null;
    }

    /// <summary>
    /// The most calendars one calendar widget combines. Each gets its own colour on the screen, from a fixed set of
    /// five that stay apart for colour-blind readers too; a sixth would have to repeat one.
    /// </summary>
    public const int MaxCalendars = 5;

    /// <summary>
    /// The family sources a calendar, waste or news widget uses, in the order chosen, and which kind they must be. A calendar
    /// widget combines several (<c>sourceIds</c>; boards saved before that have one <c>sourceId</c>), a waste or news widget uses one.
    /// </summary>
    /// <param name="widget">The widget.</param>
    /// <returns>The source ids, without repeats; empty when none is chosen or the widget uses no family source.</returns>
    public static IReadOnlyList<(Guid Id, SourceKind Kind)> SourcesOf(WidgetPlacement widget)
    {
        SourceKind? kind = widget.Kind switch { "calendar" => SourceKind.Calendar, "waste" => SourceKind.Waste, "news" => SourceKind.Feed, _ => null };
        if (kind is null) return [];
        using var doc = JsonDocument.Parse(widget.Settings);
        var s = doc.RootElement;
        var ids = new List<Guid>();
        if (kind == SourceKind.Calendar && s.TryGetProperty("sourceIds", out var many) && many.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in many.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String && Guid.TryParse(item.GetString(), out var id) && !ids.Contains(id)) ids.Add(id);
            }
        }
        else if (s.TryGetProperty("sourceId", out var one) && one.ValueKind == JsonValueKind.String && Guid.TryParse(one.GetString(), out var id))
        {
            ids.Add(id);
        }
        return ids.Select(id => (id, kind.Value)).ToList();
    }
}
