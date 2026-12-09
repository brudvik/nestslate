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
/// the calendar and waste widgets a family source (<c>sourceId</c>).
/// </summary>
public static class WidgetSources
{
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
