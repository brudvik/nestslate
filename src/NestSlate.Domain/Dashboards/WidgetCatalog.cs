namespace NestSlate.Domain.Dashboards;

/// <summary>Smallest and largest size of one widget kind, in grid cells.</summary>
/// <param name="MinWidth">Fewest columns.</param>
/// <param name="MinHeight">Fewest rows.</param>
public sealed record WidgetSize(int MinWidth, int MinHeight);

/// <summary>
/// The widget kinds a board can hold, and how small each may be. A one-row tile shows a compact line (the clock, the
/// temperature, the price, the next pickup), so a busy board still fits; lists need two rows. Kinds are the same
/// names the Angular widget library uses.
/// </summary>
public static class WidgetCatalog
{
    /// <summary>Columns in the board grid. Twelve divides into halves, thirds and quarters.</summary>
    public const int Columns = 12;

    /// <summary>Rows in the board grid. Fixed, so a board fills a screen exactly and never scrolls.</summary>
    public const int Rows = 8;

    /// <summary>
    /// Most widgets stacked on one place. A stack shows whichever card has something to show (the screen decides), so
    /// a few is plenty; more would only hide cards nobody sees.
    /// </summary>
    public const int MaxStack = 4;

    /// <summary>Most widgets on one board.</summary>
    public const int MaxWidgets = 24;

    /// <summary>Largest settings object per widget, in characters of JSON.</summary>
    public const int MaxSettingsLength = 4000;

    private static readonly Dictionary<string, WidgetSize> Sizes = new(StringComparer.Ordinal)
    {
        ["clock"] = new(2, 1),
        ["weather"] = new(2, 1),
        ["calendar"] = new(3, 2),
        ["waste"] = new(2, 1),
        ["power"] = new(2, 1),
        ["transit"] = new(3, 2),
        ["messages"] = new(2, 1),
        ["occasions"] = new(2, 1),
        ["shopping"] = new(2, 1),
        ["tasks"] = new(2, 1),
        ["photos"] = new(2, 2),
        ["smartHome"] = new(2, 1),
        ["news"] = new(2, 1),
        ["timer"] = new(2, 2),
        ["menu"] = new(2, 2),
    };

    /// <summary>The kinds, in the order Studio offers them.</summary>
    public static IReadOnlyCollection<string> Kinds => Sizes.Keys;

    /// <summary>The size rules for a kind, or <c>null</c> for an unknown kind.</summary>
    /// <param name="kind">The widget kind.</param>
    /// <returns>The rules.</returns>
    public static WidgetSize? SizeOf(string kind) => Sizes.GetValueOrDefault(kind);
}
