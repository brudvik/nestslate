using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Dashboards;
using NestSlate.Application.Devices;
using NestSlate.Application.Display;
using NestSlate.Application.Families;
using NestSlate.Application.Pairing;
using NestSlate.Application.Platform;
using NestSlate.Application.Sources;
using NestSlate.Domain.Common;
using NestSlate.Domain.Sources;
using static NestSlate.IntegrationTests.ApplicationHost;

namespace NestSlate.IntegrationTests;

/// <summary>Sources through the real handlers on MySQL 8.4: links, due jobs, snapshots and widget data on displays.</summary>
/// <param name="mysql">The shared container.</param>
public sealed class MySqlSourceFlowTests(MySqlFixture mysql) : IClassFixture<MySqlFixture>
{
    private static WidgetView Widget(string kind, int x, int y, int w, int h, string settings) =>
        new(Guid.NewGuid(), kind, x, y, w, h, JsonDocument.Parse(settings).RootElement.Clone());

    private static async Task<(Guid Family, Guid Admin)> FamilyAsync(IServiceProvider p)
    {
        var admin = await AccountAsync(p, "Kari");
        var family = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new CreateFamily(family, "Familien Berg", admin, "nb")));
        return (family, admin);
    }

    private static async Task<Guid> SourceAsync(IServiceProvider p, Guid family, Guid admin, SourceKind kind, string url)
    {
        var id = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new AddFamilySource(id, family, kind, kind.ToString(), url, admin)));
        return id;
    }

    /// <summary>From link to screen: only shown data is due, weather waits for the contact, failures keep old data.</summary>
    [Fact]
    public async Task Source_data_reaches_the_display()
    {
        var p = await StartAsync(mysql);
        var (family, admin) = await FamilyAsync(p);
        var calendar = await SourceAsync(p, family, admin, SourceKind.Calendar, "webcal://calendar.example.no/private/abc.ics");

        var listed = Assert.Single(await InScopeAsync(p, d => d.Query<ListFamilySources, IReadOnlyList<FamilySourceView>>(new ListFamilySources(family, admin))));
        Assert.Equal(("calendar.example.no", null), (listed.Host, listed.FetchedAtUtc));

        var board = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new CreateDashboard(board, family, "Kjøkken", admin)));
        var weather = Widget("weather", 0, 0, 3, 2, """{"latitude":59.41556,"longitude":10.48425,"placeName":"Horten"}""");
        var agenda = Widget("calendar", 3, 0, 3, 3, $$"""{"sourceId":"{{calendar}}"}""");
        await InScopeAsync(p, d => d.Send(new SaveDashboard(family, board, "Kjøkken", [weather, agenda], admin)));

        // Not on a screen yet, but just saved in Studio: fetched so Studio's preview fills in.
        Assert.Contains(await DueAsync(p), j => j.Key == $"source:{calendar}");

        var (code, token, device) = (PairingCode.New(), SecretToken.New(), Guid.CreateVersion7());
        await InScopeAsync(p, d => d.Send(new StartPairing(Guid.CreateVersion7(), code, token, "test")));
        await InScopeAsync(p, d => d.Send(new ApprovePairing(code, device, family, "Kjøkken", admin)));
        await InScopeAsync(p, d => d.Send(new ChooseDeviceDashboard(family, device, board, admin)));

        var job = Assert.Single(await DueAsync(p), j => j.Key == $"source:{calendar}");
        Assert.Equal(("https://calendar.example.no/private/abc.ics", SourceKind.Calendar), (job.Url, job.Kind));
        Assert.DoesNotContain(await DueAsync(p), j => j.Weather is not null && j.Key == "weather:59.42,10.48");

        var shown = await BoardAsync(p, token);
        Assert.Equal("weather_off", shown.Data[weather.Id].Status);
        Assert.Equal("waiting", shown.Data[agenda.Id].Status);

        await InScopeAsync(p, d => d.Send(new ConfigureSources("drift@example.no", null, admin)));
        Assert.Contains(await DueAsync(p), j => j.Key == "weather:59.42,10.48");

        var later = DateTime.UtcNow.AddMinutes(15);
        await InScopeAsync(p, d => d.Send(new RecordSourceResult(job.Key, """{"events":[{"title":"Fotball"}]}""", null, later)));
        Assert.DoesNotContain(await DueAsync(p), j => j.Key == job.Key);
        shown = await BoardAsync(p, token);
        Assert.Equal("ok", shown.Data[agenda.Id].Status);
        Assert.Equal("Fotball", shown.Data[agenda.Id].Data!.Value.GetProperty("events")[0].GetProperty("title").GetString());
        Assert.Equal("waiting", shown.Data[weather.Id].Status);

        await InScopeAsync(p, d => d.Send(new RecordSourceResult(job.Key, null, "source.denied", later)));
        shown = await BoardAsync(p, token);
        Assert.Equal("source.denied", shown.Data[agenda.Id].Status);
        Assert.NotNull(shown.Data[agenda.Id].Data); // the last good events stay on screen

        var counts = await InScopeAsync(p, d => d.Query<GetPlatformCounts, PlatformCounts>(new GetPlatformCounts()));
        Assert.True(counts is { WeatherEnabled: true, Families: > 0, Displays: > 0, DisplaysOnline: > 0, Sources: > 0, SnapshotsFailing: > 0 });
        Assert.NotNull(counts.LastFetchUtc);

        await InScopeAsync(p, d => d.Send(new DeleteFamilySource(family, calendar, admin)));
        Assert.Equal("no_source", (await BoardAsync(p, token)).Data[agenda.Id].Status);
    }

    /// <summary>Strangers cannot add links, bad links are refused, and boards cannot use another family's source.</summary>
    [Fact]
    public async Task Source_rules_hold()
    {
        var p = await StartAsync(mysql);
        var (family, admin) = await FamilyAsync(p);
        var (other, otherAdmin) = await FamilyAsync(p);
        var stranger = await AccountAsync(p, "Per");
        var theirs = await SourceAsync(p, other, otherAdmin, SourceKind.Waste, "https://kommune.example.no/tommekalender.ics");

        await Assert.ThrowsAsync<NotFoundException>(() => SourceAsync(p, family, stranger, SourceKind.Calendar, "https://x.example.no/a.ics"));
        foreach (var bad in new[] { "ftp://x.example.no/a.ics", "not a link", "https://user:pw@x.example.no/a.ics" })
        {
            var e = await Assert.ThrowsAsync<DomainException>(() => SourceAsync(p, family, admin, SourceKind.Calendar, bad));
            Assert.Equal("source.invalid_url", e.Code);
        }

        var board = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new CreateDashboard(board, family, "Gang", admin)));
        var refused = await Assert.ThrowsAsync<DomainException>(() => InScopeAsync(p, d => d.Send(new SaveDashboard(family, board, "Gang",
            [Widget("waste", 0, 0, 2, 2, $$"""{"sourceId":"{{theirs}}"}""")], admin))));
        Assert.Equal("dashboard.unknown_source", refused.Code);

        var invalid = await Assert.ThrowsAsync<DomainException>(() => InScopeAsync(p, d => d.Send(new ConfigureSources("ikke en kontakt", null, admin))));
        Assert.Equal("sources.contact_invalid", invalid.Code);
    }

    /// <summary>Power is fetched for every shown area; transit waits for the Entur client name; bad settings count as none.</summary>
    [Fact]
    public async Task Power_and_transit_jobs_follow_settings()
    {
        var p = await StartAsync(mysql);
        var (family, admin) = await FamilyAsync(p);
        var board = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new CreateDashboard(board, family, "Gang", admin)));
        var power = Widget("power", 0, 0, 3, 2, """{"area":"NO1"}""");
        var transit = Widget("transit", 3, 0, 3, 3, """{"stopPlaceId":"NSR:StopPlace:58366","stopName":"Jernbanetorget"}""");
        var broken = Widget("power", 6, 0, 3, 2, """{"area":"SE3"}""");
        await InScopeAsync(p, d => d.Send(new SaveDashboard(family, board, "Gang", [power, transit, broken], admin)));
        var (code, token, device) = (PairingCode.New(), SecretToken.New(), Guid.CreateVersion7());
        await InScopeAsync(p, d => d.Send(new StartPairing(Guid.CreateVersion7(), code, token, "test")));
        await InScopeAsync(p, d => d.Send(new ApprovePairing(code, device, family, "Gang", admin)));
        await InScopeAsync(p, d => d.Send(new ChooseDeviceDashboard(family, device, board, admin)));

        await InScopeAsync(p, d => d.Send(new ConfigureSources(null, null, admin)));
        var due = await DueAsync(p);
        Assert.Contains(due, j => j.PowerArea == "NO1" && j.Key == "power:NO1");
        Assert.DoesNotContain(due, j => j.StopPlaceId is not null);
        var shown = await BoardAsync(p, token);
        Assert.Equal(("transit_off", "no_source"), (shown.Data[transit.Id].Status, shown.Data[broken.Id].Status));

        await InScopeAsync(p, d => d.Send(new ConfigureSources(null, "familienberg-nestslate", admin)));
        Assert.Contains(await DueAsync(p), j => j.StopPlaceId == "NSR:StopPlace:58366");
        Assert.Equal("waiting", (await BoardAsync(p, token)).Data[transit.Id].Status);

        var bad = await Assert.ThrowsAsync<DomainException>(() => InScopeAsync(p, d => d.Send(new ConfigureSources(null, "ingen bindestrek", admin))));
        Assert.Equal("sources.client_name_invalid", bad.Code);
    }

    /// <summary>One widget combines several calendars; each screen's board picks its own; at most five, all the family's own.</summary>
    [Fact]
    public async Task A_calendar_widget_combines_the_calendars_chosen_for_it()
    {
        var p = await StartAsync(mysql);
        var (family, admin) = await FamilyAsync(p);
        var home = await SourceAsync(p, family, admin, SourceKind.Calendar, "https://cal.example.no/home.ics");
        var school = await SourceAsync(p, family, admin, SourceKind.Calendar, "https://cal.example.no/school.ics");
        var board = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new CreateDashboard(board, family, "Kjøkken", admin)));
        var agenda = Widget("calendar", 0, 0, 4, 4, $$"""{"sourceIds":["{{school}}","{{home}}"]}""");
        await InScopeAsync(p, d => d.Send(new SaveDashboard(family, board, "Kjøkken", [agenda], admin)));
        var (code, token, device) = (PairingCode.New(), SecretToken.New(), Guid.CreateVersion7());
        await InScopeAsync(p, d => d.Send(new StartPairing(Guid.CreateVersion7(), code, token, "test")));
        await InScopeAsync(p, d => d.Send(new ApprovePairing(code, device, family, "Kjøkken", admin)));
        await InScopeAsync(p, d => d.Send(new ChooseDeviceDashboard(family, device, board, admin)));

        var due = await DueAsync(p);
        Assert.Contains(due, j => j.Key == $"source:{home}");
        Assert.Contains(due, j => j.Key == $"source:{school}");
        var later = DateTime.UtcNow.AddMinutes(15);
        await InScopeAsync(p, d => d.Send(new RecordSourceResult($"source:{home}",
            """{"events":[{"title":"Middag","start":"2026-12-10T16:00:00Z","end":"2026-12-10T17:00:00Z","allDay":false}]}""", null, later)));
        await InScopeAsync(p, d => d.Send(new RecordSourceResult($"source:{school}",
            """{"events":[{"title":"Foreldremøte","start":"2026-12-10T18:00:00Z","end":"2026-12-10T19:00:00Z","allDay":false}]}""", null, later)));

        var data = (await BoardAsync(p, token)).Data[agenda.Id];
        Assert.Equal("ok", data.Status);
        Assert.Equal(["Calendar", "Calendar"], data.Data!.Value.GetProperty("calendars").EnumerateArray().Select(c => c.GetProperty("name").GetString()));
        var events = data.Data.Value.GetProperty("events").EnumerateArray().Select(e => (e.GetProperty("title").GetString(), e.GetProperty("calendar").GetInt32()));
        Assert.Equal([("Middag", 1), ("Foreldremøte", 0)], events);

        // Studio's preview: the same data for a layout not yet saved; a stranger is refused, another family's source is none.
        var draft = Widget("calendar", 4, 0, 4, 3, $$"""{"sourceIds":["{{home}}"]}""");
        var foreignDraft = Widget("calendar", 8, 0, 4, 3, $$"""{"sourceIds":["{{Guid.NewGuid()}}"]}""");
        var preview = await InScopeAsync(p, d => d.Query<PreviewWidgetData, IReadOnlyDictionary<Guid, WidgetData>>(
            new PreviewWidgetData(family, [draft, foreignDraft], admin)));
        Assert.Equal(("ok", "no_source"), (preview[draft.Id].Status, preview[foreignDraft.Id].Status));
        var stranger = await AccountAsync(p, "Siri");
        await Assert.ThrowsAsync<NotFoundException>(() => InScopeAsync(p, d => d.Query<PreviewWidgetData, IReadOnlyDictionary<Guid, WidgetData>>(
            new PreviewWidgetData(family, [draft], stranger))));

        var six = string.Join(",", Enumerable.Range(0, 6).Select(_ => $"\"{Guid.NewGuid()}\""));
        var tooMany = await Assert.ThrowsAsync<DomainException>(() => InScopeAsync(p, d => d.Send(new SaveDashboard(family, board, "Kjøkken",
            [Widget("calendar", 0, 0, 4, 4, $$"""{"sourceIds":[{{six}}]}""")], admin))));
        Assert.Equal("dashboard.too_many_calendars", tooMany.Code);
        var foreign = await Assert.ThrowsAsync<DomainException>(() => InScopeAsync(p, d => d.Send(new SaveDashboard(family, board, "Kjøkken",
            [Widget("calendar", 0, 0, 4, 4, $$"""{"sourceIds":["{{home}}","{{Guid.NewGuid()}}"]}""")], admin))));
        Assert.Equal("dashboard.unknown_source", foreign.Code);
    }

    private static Task<IReadOnlyList<SourceJob>> DueAsync(IServiceProvider p) =>
        InScopeAsync(p, d => d.Query<ListDueSourceJobs, IReadOnlyList<SourceJob>>(new ListDueSourceJobs(100)));

    private static async Task<DisplayBoard> BoardAsync(IServiceProvider p, string token) =>
        (await InScopeAsync(p, d => d.Query<GetDisplayBoard, DisplayBoard?>(new GetDisplayBoard(token))))!;
}
