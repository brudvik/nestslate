using System.Text.Json;
using NestSlate.Domain.Dashboards;

namespace NestSlate.Application.Dashboards;

/// <summary>A board in the family's list.</summary>
/// <param name="Id">The board.</param>
/// <param name="Name">Its name.</param>
/// <param name="WidgetCount">How many widgets it has.</param>
/// <param name="DeviceCount">How many displays show it.</param>
/// <param name="UpdatedAtUtc">When it was last saved.</param>
public sealed record DashboardSummary(Guid Id, string Name, int WidgetCount, int DeviceCount, DateTime UpdatedAtUtc);

/// <summary>A widget as Studio and displays receive it, with its settings as JSON.</summary>
/// <param name="Id">Stable id.</param>
/// <param name="Kind">Widget kind.</param>
/// <param name="X">First column.</param>
/// <param name="Y">First row.</param>
/// <param name="Width">Columns covered.</param>
/// <param name="Height">Rows covered.</param>
/// <param name="Settings">Settings object.</param>
public sealed record WidgetView(Guid Id, string Kind, int X, int Y, int Width, int Height, JsonElement Settings)
{
    /// <summary>The view of a stored widget.</summary>
    /// <param name="w">The widget.</param>
    /// <returns>The view.</returns>
    public static WidgetView From(WidgetPlacement w)
    {
        using var doc = JsonDocument.Parse(w.Settings);
        return new WidgetView(w.Id, w.Kind, w.X, w.Y, w.Width, w.Height, doc.RootElement.Clone());
    }

    /// <summary>The widget to store.</summary>
    /// <returns>The placement; settings default to an empty object.</returns>
    public WidgetPlacement ToPlacement() => new(Id, Kind ?? "", X, Y, Width, Height,
        Settings.ValueKind == JsonValueKind.Undefined ? "{}" : Settings.GetRawText());
}

/// <summary>A board with its layout.</summary>
/// <param name="Id">The board.</param>
/// <param name="Name">Its name.</param>
/// <param name="Widgets">Its widgets.</param>
/// <param name="UpdatedAtUtc">When it was last saved.</param>
/// <param name="CanEdit">Whether the asker may change it (family administrators).</param>
public sealed record DashboardDetails(Guid Id, string Name, IReadOnlyList<WidgetView> Widgets, DateTime UpdatedAtUtc, bool CanEdit);
