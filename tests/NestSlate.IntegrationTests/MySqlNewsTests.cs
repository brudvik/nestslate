using System.Text.Json;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Dashboards;
using NestSlate.Application.Devices;
using NestSlate.Application.Display;
using NestSlate.Application.Pairing;
using NestSlate.Application.Sources;
using NestSlate.Domain.Sources;
using static NestSlate.IntegrationTests.ApplicationHost;

namespace NestSlate.IntegrationTests;

/// <summary>A news widget makes its feed a job for the worker, and the display gets the headlines; a source of another kind is refused when saving.</summary>
/// <param name="mysql">The shared container.</param>
public sealed class MySqlNewsTests(MySqlFixture mysql) : IClassFixture<MySqlFixture>
{
    [Fact]
    public async Task A_feed_on_a_shown_board_is_fetched_and_shown()
    {
        var p = await StartAsync(mysql);
        var (family, admin, _, _) = await MySqlFamilyContentTests.FamilyAsync(p);
        var (feed, calendar) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        await InScopeAsync(p, d => d.Send(new AddFamilySource(feed, family, SourceKind.Feed, "NRK", "https://www.nrk.no/toppsaker.rss", admin)));
        await InScopeAsync(p, d => d.Send(new AddFamilySource(calendar, family, SourceKind.Calendar, "Kalender", "https://example.com/c.ics", admin)));
        var board = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new CreateDashboard(board, family, "Gang", admin)));
        var news = new WidgetView(Guid.NewGuid(), "news", 0, 0, 4, 2, JsonDocument.Parse($$"""{"sourceId":"{{feed}}"}""").RootElement.Clone());
        var wrong = new WidgetView(Guid.NewGuid(), "news", 4, 0, 4, 2, JsonDocument.Parse($$"""{"sourceId":"{{calendar}}"}""").RootElement.Clone());
        var refused = await Assert.ThrowsAsync<NestSlate.Domain.Common.DomainException>(() =>
            InScopeAsync(p, d => d.Send(new SaveDashboard(family, board, "Gang", [news, wrong], admin))));
        Assert.Equal("dashboard.unknown_source", refused.Code);
        await InScopeAsync(p, d => d.Send(new SaveDashboard(family, board, "Gang", [news], admin)));
        var (code, token, device) = (PairingCode.New(), SecretToken.New(), Guid.CreateVersion7());
        await InScopeAsync(p, d => d.Send(new StartPairing(Guid.CreateVersion7(), code, token, "test")));
        await InScopeAsync(p, d => d.Send(new ApprovePairing(code, device, family, "Gang", admin)));
        await InScopeAsync(p, d => d.Send(new ChooseDeviceDashboard(family, device, board, admin)));

        var jobs = await InScopeAsync(p, d => d.Query<ListDueSourceJobs, IReadOnlyList<SourceJob>>(new ListDueSourceJobs(50)));
        var job = Assert.Single(jobs, j => j.Kind == SourceKind.Feed && j.Url == "https://www.nrk.no/toppsaker.rss");
        await InScopeAsync(p, d => d.Send(new RecordSourceResult(job.Key, """{"title":"NRK","items":[{"title":"Hei","link":"https://nrk.no/1"}]}""",
            null, DateTime.UtcNow.AddMinutes(20))));

        var shown = (await InScopeAsync(p, d => d.Query<GetDisplayBoard, DisplayBoard?>(new GetDisplayBoard(token))))!;
        Assert.Equal("Hei", shown.Data[news.Id].Data!.Value.GetProperty("items")[0].GetProperty("title").GetString());
    }
}
