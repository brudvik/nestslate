using System.Text.Json;
using NestSlate.Application.Dashboards;
using NestSlate.Domain.Dashboards;

namespace NestSlate.Application.Display;

/// <summary>
/// Leaves widgets marked private (<c>"private": true</c> in their settings) out of what a display in a shared space
/// gets. This happens on the server, so neither the widget nor its data ever reaches such a display.
/// </summary>
internal static class WidgetPrivacy
{
    /// <summary>Whether a widget is marked private.</summary>
    /// <param name="w">The widget.</param>
    /// <returns><c>true</c> when its settings say <c>"private": true</c>.</returns>
    public static bool IsPrivate(WidgetPlacement w)
    {
        try
        {
            using var doc = JsonDocument.Parse(w.Settings);
            return doc.RootElement.ValueKind == JsonValueKind.Object
                && doc.RootElement.TryGetProperty("private", out var p) && p.ValueKind == JsonValueKind.True;
        }
        catch (JsonException)
        {
            // Settings are checked when saved; if one is unreadable anyway, hiding it is the safe answer.
            return true;
        }
    }

    /// <summary>The widgets a display may show.</summary>
    /// <param name="widgets">The board's or layout's widgets.</param>
    /// <param name="shared">Whether the display stands in a shared space.</param>
    /// <returns>All of them, or those not marked private.</returns>
    public static IReadOnlyList<WidgetPlacement> Visible(IEnumerable<WidgetPlacement> widgets, bool shared) =>
        shared ? widgets.Where(w => !IsPrivate(w)).ToList() : widgets.ToList();

    /// <summary>A layout with only the widgets a display may show.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="shared">Whether the display stands in a shared space.</param>
    /// <returns>The layout to send.</returns>
    public static BoardLayout Visible(BoardLayout layout, bool shared) => layout with { Widgets = Visible(layout.Widgets, shared) };

    /// <summary>The widgets of a board and all its layouts as a display may show them.</summary>
    /// <param name="board">The board.</param>
    /// <param name="shared">Whether the display stands in a shared space.</param>
    /// <returns>Its widgets and layouts.</returns>
    public static (IReadOnlyList<WidgetPlacement> Widgets, IReadOnlyList<BoardLayout> Layouts) Visible(Dashboard board, bool shared) =>
        (Visible(board.Widgets, shared), board.Layouts.Select(l => Visible(l, shared)).ToList());

    /// <summary>The views of a board's widgets and layouts.</summary>
    /// <param name="shown">The widgets and layouts to send.</param>
    /// <returns>Their views.</returns>
    public static (IReadOnlyList<WidgetView> Widgets, IReadOnlyList<LayoutView> Layouts) Views(
        (IReadOnlyList<WidgetPlacement> Widgets, IReadOnlyList<BoardLayout> Layouts) shown) =>
        (shown.Widgets.Select(WidgetView.From).ToList(), shown.Layouts.Select(LayoutView.From).ToList());
}
