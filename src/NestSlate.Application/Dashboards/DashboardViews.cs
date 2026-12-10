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
/// <param name="Layouts">Its other layouts for parts of the day.</param>
public sealed record DashboardDetails(Guid Id, string Name, IReadOnlyList<WidgetView> Widgets, DateTime UpdatedAtUtc, bool CanEdit,
    IReadOnlyList<LayoutView> Layouts);

/// <summary>Another layout of a board for part of the day, as the portal and screens see it.</summary>
/// <param name="Id">The layout.</param>
/// <param name="Name">Its name, for example «Kveld».</param>
/// <param name="StartMinute">When it starts, minutes after midnight in the screen's time zone.</param>
/// <param name="EndMinute">When it ends; earlier than the start when it runs past midnight.</param>
/// <param name="Widgets">Its widgets.</param>
public sealed record LayoutView(Guid Id, string Name, int StartMinute, int EndMinute, IReadOnlyList<WidgetView> Widgets)
{
    /// <summary>Builds the view of a stored layout.</summary>
    /// <param name="l">The layout.</param>
    /// <returns>The view.</returns>
    public static LayoutView From(BoardLayout l) => new(l.Id, l.Name, l.StartMinute, l.EndMinute, l.Widgets.Select(WidgetView.From).ToList());

    /// <summary>The layout to store.</summary>
    /// <returns>The layout.</returns>
    public BoardLayout ToLayout() => new(Id, Name ?? "", StartMinute, EndMinute, (Widgets ?? []).Select(w => w.ToPlacement()).ToList());
}
