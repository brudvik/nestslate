namespace NestSlate.Domain.Dashboards;

/// <summary>
/// One widget on a board: its kind, where it sits in the 12×8 grid (zero-based column and row, width and height in
/// cells) and its settings as a JSON object. Settings never hold secrets: keys and private links live in sources.
/// </summary>
/// <param name="Id">Stable id, so Studio and displays can follow a widget while it moves.</param>
/// <param name="Kind">The widget kind, see <see cref="WidgetCatalog"/>.</param>
/// <param name="X">First column, 0–11.</param>
/// <param name="Y">First row, 0–7.</param>
/// <param name="Width">Columns covered.</param>
/// <param name="Height">Rows covered.</param>
/// <param name="Settings">The widget's settings as a JSON object, for example <c>{"showSeconds":true}</c>.</param>
public sealed record WidgetPlacement(Guid Id, string Kind, int X, int Y, int Width, int Height, string Settings)
{
    /// <summary>Whether two widgets cover a common cell.</summary>
    /// <param name="other">The other widget.</param>
    /// <returns><c>true</c> when they overlap.</returns>
    public bool Overlaps(WidgetPlacement other) =>
        X < other.X + other.Width && other.X < X + Width && Y < other.Y + other.Height && other.Y < Y + Height;

    /// <summary>Whether two widgets cover exactly the same cells: then they are a stack, not an overlap.</summary>
    /// <param name="other">The other widget.</param>
    /// <returns><c>true</c> when they are stacked.</returns>
    public bool SameCells(WidgetPlacement other) => X == other.X && Y == other.Y && Width == other.Width && Height == other.Height;
}
