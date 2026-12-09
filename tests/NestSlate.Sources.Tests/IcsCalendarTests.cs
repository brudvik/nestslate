namespace NestSlate.Sources.Tests;

/// <summary>ICS links become the events of a window, with repeats expanded and times in the family's zone.</summary>
public class IcsCalendarTests
{
    private static readonly TimeZoneInfo Oslo = TimeZoneInfo.FindSystemTimeZoneById("Europe/Oslo");

    private const string Ics = """
        BEGIN:VCALENDAR
        VERSION:2.0
        PRODID:-//test//EN
        BEGIN:VEVENT
        UID:weekly@test
        DTSTART;TZID=Europe/Oslo:20261201T170000
        DTEND;TZID=Europe/Oslo:20261201T180000
        RRULE:FREQ=WEEKLY;COUNT=10
        SUMMARY:Fotball
        LOCATION:Bakkenteigen
        END:VEVENT
        BEGIN:VEVENT
        UID:allday@test
        DTSTART;VALUE=DATE:20261210
        DTEND;VALUE=DATE:20261212
        SUMMARY:Juleferie hytta
        END:VEVENT
        BEGIN:VEVENT
        UID:floating@test
        DTSTART:20261209T080000
        DTEND:20261209T090000
        SUMMARY:Frokostmøte
        END:VEVENT
        BEGIN:VEVENT
        UID:past@test
        DTSTART:20261101T080000Z
        DTEND:20261101T090000Z
        SUMMARY:Gammelt
        END:VEVENT
        END:VCALENDAR
        """;

    [Fact]
    public void Expands_repeats_and_keeps_the_window()
    {
        var from = new DateTime(2026, 12, 8, 23, 0, 0, DateTimeKind.Utc); // 9 December, midnight in Oslo
        var events = IcsCalendar.Events(Ics, from, from.AddDays(14), Oslo, 40);

        Assert.DoesNotContain(events, e => e.Title == "Gammelt");
        var football = events.Where(e => e.Title == "Fotball").ToList();
        Assert.Equal(2, football.Count); // 15 and 22 December
        Assert.Equal("2026-12-15T16:00:00Z", football[0].Start);
        Assert.Equal("Bakkenteigen", football[0].Location);
    }

    [Fact]
    public void All_day_events_are_dates_with_an_inclusive_last_day()
    {
        var from = new DateTime(2026, 12, 8, 23, 0, 0, DateTimeKind.Utc);
        var trip = IcsCalendar.Events(Ics, from, from.AddDays(14), Oslo, 40).Single(e => e.Title == "Juleferie hytta");

        Assert.True(trip.AllDay);
        Assert.Equal(("2026-12-10", "2026-12-11"), (trip.Start, trip.End));
    }

    [Fact]
    public void Floating_times_are_read_in_the_family_time_zone()
    {
        var from = new DateTime(2026, 12, 8, 23, 0, 0, DateTimeKind.Utc);
        var breakfast = IcsCalendar.Events(Ics, from, from.AddDays(1), Oslo, 40).Single(e => e.Title == "Frokostmøte");
        Assert.Equal("2026-12-09T07:00:00Z", breakfast.Start);
    }

    [Fact]
    public void Sorted_and_capped()
    {
        var from = new DateTime(2026, 12, 8, 23, 0, 0, DateTimeKind.Utc);
        var events = IcsCalendar.Events(Ics, from, from.AddDays(60), Oslo, 3);
        Assert.Equal(3, events.Count);
        Assert.Equal(["Frokostmøte", "Juleferie hytta", "Fotball"], events.Select(e => e.Title));
    }

    [Fact]
    public void Garbage_is_refused()
    {
        var e = Assert.Throws<SourceException>(() => IcsCalendar.Events("<html>not a calendar</html>", DateTime.UtcNow, DateTime.UtcNow.AddDays(1), Oslo, 10));
        Assert.Equal(SourceErrors.InvalidCalendar, e.Code);
    }
}
