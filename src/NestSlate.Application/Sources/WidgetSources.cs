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
/// the calendar and waste widgets a family source (<c>sourceId</c>), the power widget a price area (<c>area</c>,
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

    /// <summary>The family source a calendar or waste widget uses, and which kind it must be.</summary>
    /// <param name="widget">The widget.</param>
    /// <returns>The source id and kind, or <c>null</c>.</returns>
    public static (Guid Id, SourceKind Kind)? SourceOf(WidgetPlacement widget)
    {
        SourceKind? kind = widget.Kind switch { "calendar" => SourceKind.Calendar, "waste" => SourceKind.Waste, _ => null };
        if (kind is null) return null;
        using var doc = JsonDocument.Parse(widget.Settings);
        return doc.RootElement.TryGetProperty("sourceId", out var id) && id.ValueKind == JsonValueKind.String
            && Guid.TryParse(id.GetString(), out var sourceId) ? (sourceId, kind.Value) : null;
    }
}
