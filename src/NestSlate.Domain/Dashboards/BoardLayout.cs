namespace NestSlate.Domain.Dashboards;

/// <summary>
/// Another layout of a board for part of the day, for example «Kveld» from 17:00 to 22:00: the screen shows these
/// widgets instead of the board's own while the time is within the window, in the screen's time zone. Outside every
/// window the board's own layout shows. The window may run past midnight (start later than end).
/// </summary>
/// <param name="Id">The layout (chosen by the portal).</param>
/// <param name="Name">Shown in Studio, for example «Kveld».</param>
/// <param name="StartMinute">When it starts, minutes after midnight (0–1439).</param>
/// <param name="EndMinute">When it ends, minutes after midnight (0–1439), not equal to the start.</param>
/// <param name="Widgets">Its widgets, checked like the board's own.</param>
public sealed record BoardLayout(Guid Id, string Name, int StartMinute, int EndMinute, IReadOnlyList<WidgetPlacement> Widgets)
{
    /// <summary>Longest layout name.</summary>
    public const int MaxNameLength = 40;

    /// <summary>Most layouts besides the board's own.</summary>
    public const int MaxLayouts = 3;
}
