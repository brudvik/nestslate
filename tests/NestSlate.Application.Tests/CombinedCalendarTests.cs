using System.Text.Json;
using NestSlate.Application.Display;
using NestSlate.Application.Sources;
using NestSlate.Domain.Dashboards;
using NestSlate.Domain.Sources;

namespace NestSlate.Application.Tests;

/// <summary>A calendar widget combines the calendars chosen for it, in that order; old boards with one calendar still work.</summary>
public class CombinedCalendarTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    private static FamilySource Calendar(string name) =>
        new(Guid.CreateVersion7(), Guid.NewGuid(), SourceKind.Calendar, name, "secret", "cal.example.no", Guid.NewGuid(), Now);

    private static SourceSnapshot Snapshot(FamilySource source, string events)
    {
        var snap = new SourceSnapshot(source.SnapshotKey);
        snap.Store($$"""{"events":[{{events}}]}""", Now, Now.AddMinutes(30));
        return snap;
    }

    [Fact]
    public void Sources_are_read_in_order_without_repeats_and_old_boards_keep_their_one_calendar()
    {
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());
        var many = new WidgetPlacement(Guid.NewGuid(), "calendar", 0, 0, 3, 3, $$"""{"sourceIds":["{{b}}","{{a}}","{{b}}","not-a-guid"]}""");
        var old = new WidgetPlacement(Guid.NewGuid(), "calendar", 0, 0, 3, 3, $$"""{"sourceId":"{{a}}"}""");
        var waste = new WidgetPlacement(Guid.NewGuid(), "waste", 0, 0, 2, 2, $$"""{"sourceIds":["{{a}}"],"sourceId":"{{b}}"}""");

        Assert.Equal([b, a], WidgetSources.SourcesOf(many).Select(s => s.Id));
        Assert.Equal([a], WidgetSources.SourcesOf(old).Select(s => s.Id));
        Assert.Equal([(b, SourceKind.Waste)], WidgetSources.SourcesOf(waste));
    }

    [Fact]
    public void Events_are_merged_by_time_and_say_which_calendar_they_came_from()
    {
        var (family, work) = (Calendar("Familien"), Calendar("Jobb"));
        var snapshots = new Dictionary<string, SourceSnapshot>
        {
            [family.SnapshotKey] = Snapshot(family, """{"title":"Fotball","start":"2026-12-10T17:00:00Z","end":"2026-12-10T18:00:00Z","allDay":false}"""),
            [work.SnapshotKey] = Snapshot(work, """{"title":"Møte","start":"2026-12-10T08:00:00Z","end":"2026-12-10T09:00:00Z","allDay":false}"""),
        };

        var result = CalendarMerge.Combine([family, work], snapshots);

        Assert.Equal("ok", result.Status);
        var data = result.Data!.Value;
        Assert.Equal(["Familien", "Jobb"], data.GetProperty("calendars").EnumerateArray().Select(c => c.GetProperty("name").GetString()));
        var events = data.GetProperty("events").EnumerateArray().Select(e => (e.GetProperty("title").GetString(), e.GetProperty("calendar").GetInt32()));
        Assert.Equal([("Møte", 1), ("Fotball", 0)], events);
    }

    [Fact]
    public void A_broken_calendar_shows_its_error_while_the_others_still_show()
    {
        var (family, broken, waiting) = (Calendar("Familien"), Calendar("Skole"), Calendar("Ny"));
        var failed = new SourceSnapshot(broken.SnapshotKey);
        failed.Fail("source.denied", Now.AddMinutes(5));
        var snapshots = new Dictionary<string, SourceSnapshot>
        {
            [family.SnapshotKey] = Snapshot(family, """{"title":"Middag","start":"2026-12-10T16:00:00Z","end":"2026-12-10T17:00:00Z","allDay":false}"""),
            [broken.SnapshotKey] = failed,
        };

        var result = CalendarMerge.Combine([family, broken, waiting], snapshots);
        Assert.Equal("source.denied", result.Status);
        Assert.Single(result.Data!.Value.GetProperty("events").EnumerateArray());

        Assert.Equal("waiting", CalendarMerge.Combine([waiting], snapshots).Status);
        Assert.Null(CalendarMerge.Combine([waiting], snapshots).Data);
    }
}
