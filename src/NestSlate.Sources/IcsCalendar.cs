using System.Globalization;
using Ical.Net;
using Ical.Net.CalendarComponents;
using Ical.Net.DataTypes;

namespace NestSlate.Sources;

/// <summary>A calendar event as the calendar widget shows it.</summary>
/// <param name="Title">The summary.</param>
/// <param name="Start">UTC time (<c>…Z</c>) for timed events, a date (<c>yyyy-MM-dd</c>) for all-day events.</param>
/// <param name="End">The same format as <paramref name="Start"/>; for all-day events the last day, inclusive.</param>
/// <param name="AllDay">Whether it lasts whole days.</param>
/// <param name="Location">Where, if given.</param>
public sealed record CalendarEntry(string Title, string Start, string End, bool AllDay, string? Location);

/// <summary>
/// Reads ICS text into the events of a window, with repeating events expanded (Ical.Net). Floating times (no time
/// zone) are read in the family's time zone.
/// </summary>
public static class IcsCalendar
{
    /// <summary>The events that overlap a window, sorted by start.</summary>
    /// <param name="ics">The ICS text.</param>
    /// <param name="fromUtc">Window start.</param>
    /// <param name="toUtc">Window end.</param>
    /// <param name="timeZone">The family's time zone, for floating times and all-day dates.</param>
    /// <param name="max">Most events to return.</param>
    /// <returns>The events.</returns>
    /// <exception cref="SourceException"><see cref="SourceErrors.InvalidCalendar"/>.</exception>
    public static IReadOnlyList<CalendarEntry> Events(string ics, DateTime fromUtc, DateTime toUtc, TimeZoneInfo timeZone, int max)
    {
        Ical.Net.Calendar calendar;
        try
        {
            calendar = Ical.Net.Calendar.Load(ics) ?? throw new SourceException(SourceErrors.InvalidCalendar);
        }
        catch (Exception e) when (e is not SourceException)
        {
            throw new SourceException(SourceErrors.InvalidCalendar);
        }

        var entries = new List<(DateTime SortKey, CalendarEntry Entry)>();
        // Start a day early so all-day events and events already running are included.
        foreach (var occurrence in calendar.GetOccurrences(new CalDateTime(fromUtc.AddDays(-1), "UTC")))
        {
            var start = occurrence.Period.StartTime;
            var startUtc = ToUtc(start, timeZone);
            if (startUtc >= toUtc) break;
            if (occurrence.Source is not CalendarEvent e) continue;
            var end = occurrence.Period.EffectiveEndTime ?? start;
            var endUtc = ToUtc(end, timeZone);
            if (endUtc <= fromUtc && !(endUtc == startUtc && startUtc >= fromUtc)) continue;

            var allDay = !start.HasTime;
            var entry = allDay
                ? new CalendarEntry(Title(e), Date(start), Date(LastDay(start, end)), true, Clean(e.Location))
                : new CalendarEntry(Title(e), Iso(startUtc), Iso(endUtc), false, Clean(e.Location));
            entries.Add((startUtc, entry));
            if (entries.Count >= max * 4) break;
        }
        return entries.OrderBy(x => x.SortKey).Select(x => x.Entry).Take(max).ToList();
    }

    private static DateTime ToUtc(CalDateTime value, TimeZoneInfo timeZone)
    {
        if (!value.HasTime) return TimeZoneInfo.ConvertTimeToUtc(value.Date.ToDateTime(TimeOnly.MinValue), timeZone);
        if (value.TzId is null) return TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(value.Value, DateTimeKind.Unspecified), timeZone);
        return value.AsUtc;
    }

    private static CalDateTime LastDay(CalDateTime start, CalDateTime end) =>
        end.Date > start.Date ? new CalDateTime(end.Date.AddDays(-1)) : start;

    private static string Title(CalendarEvent e) => Clean(e.Summary) ?? "—";

    private static string? Clean(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Trim() is { Length: > 200 } t ? t[..200] : text.Trim();

    private static string Date(CalDateTime value) => value.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string Iso(DateTime utc) => utc.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
}
