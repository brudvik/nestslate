using System.Text.Json;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Dashboards;
using NestSlate.Application.Devices;
using NestSlate.Application.Display;
using NestSlate.Application.Families;
using NestSlate.Application.Pairing;
using NestSlate.Application.Sources;
using NestSlate.Domain.Common;
using static NestSlate.IntegrationTests.ApplicationHost;

namespace NestSlate.IntegrationTests;

/// <summary>Rotation between boards on MySQL 8.4: one answer with every board, counted as shown, and a deleted board handed over.</summary>
/// <param name="mysql">The shared container.</param>
public sealed class MySqlRotationTests(MySqlFixture mysql) : IClassFixture<MySqlFixture>
{
    private static WidgetView Widget(string kind, int x, string settings) =>
        new(Guid.NewGuid(), kind, x, 0, 3, 2, JsonDocument.Parse(settings).RootElement.Clone());

    [Fact]
    public async Task A_display_takes_turns_between_boards()
    {
        var p = await StartAsync(mysql);
        var admin = await AccountAsync(p, "Kari");
        var family = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new CreateFamily(family, "Familien Berg", admin, "nb")));
        var (main, second, foreign) = (Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7());
        await InScopeAsync(p, d => d.Send(new CreateDashboard(main, family, "Gang", admin)));
        await InScopeAsync(p, d => d.Send(new CreateDashboard(second, family, "Strøm", admin)));
        var power = Widget("power", 0, """{"area":"NO1"}""");
        await InScopeAsync(p, d => d.Send(new SaveDashboard(family, second, "Strøm", [power], admin)));

        var (code, token, device) = (PairingCode.New(), SecretToken.New(), Guid.CreateVersion7());
        await InScopeAsync(p, d => d.Send(new StartPairing(Guid.CreateVersion7(), code, token, "test")));
        await InScopeAsync(p, d => d.Send(new ApprovePairing(code, device, family, "Gang", admin)));
        await InScopeAsync(p, d => d.Send(new ChooseDeviceDashboard(family, device, main, admin)));
        await InScopeAsync(p, d => d.Send(new SetDeviceRotation(family, device, [second], 30, admin)));

        var board = (await InScopeAsync(p, d => d.Query<GetDisplayBoard, DisplayBoard?>(new GetDisplayBoard(token))))!;
        Assert.Equal((main, 30), (board.Id, board.RotationSeconds));
        Assert.Equal(second, Assert.Single(board.Rotation).Id);
        Assert.True(board.Data.ContainsKey(power.Id));
        var summaries = await InScopeAsync(p, d => d.Query<ListDashboards, IReadOnlyList<DashboardSummary>>(new ListDashboards(family, admin)));
        Assert.Equal(1, summaries.Single(s => s.Id == second).DeviceCount);
        var due = await InScopeAsync(p, d => d.Query<ListDueSourceJobs, IReadOnlyList<SourceJob>>(new ListDueSourceJobs(100)));
        Assert.Contains(due, j => j.PowerArea == "NO1");
        var listed = Assert.Single(await InScopeAsync(p, d => d.Query<ListFamilyDevices, IReadOnlyList<DeviceView>>(new ListFamilyDevices(family, admin))));
        Assert.Equal([second], listed.Rotation);

        await Assert.ThrowsAsync<NotFoundException>(() => InScopeAsync(p, d => d.Send(new SetDeviceRotation(family, device, [foreign], 30, admin))));

        await InScopeAsync(p, d => d.Send(new DeleteDashboard(family, main, admin)));
        board = (await InScopeAsync(p, d => d.Query<GetDisplayBoard, DisplayBoard?>(new GetDisplayBoard(token))))!;
        Assert.Equal(second, board.Id);
        Assert.Empty(board.Rotation);
    }
}
