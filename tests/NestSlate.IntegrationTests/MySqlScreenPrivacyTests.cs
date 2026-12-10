using System.Text.Json;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Dashboards;
using NestSlate.Application.Devices;
using NestSlate.Application.Display;
using NestSlate.Application.Families;
using NestSlate.Application.Pairing;
using static NestSlate.IntegrationTests.ApplicationHost;

namespace NestSlate.IntegrationTests;

/// <summary>A display in a shared space never gets private widgets or their data, on any board or layout it shows.</summary>
/// <param name="mysql">The shared container.</param>
public sealed class MySqlScreenPrivacyTests(MySqlFixture mysql) : IClassFixture<MySqlFixture>
{
    private static WidgetView Widget(string kind, int x, string settings) =>
        new(Guid.NewGuid(), kind, x, 0, 3, 2, JsonDocument.Parse(settings).RootElement.Clone());

    [Fact]
    public async Task Private_widgets_stay_off_displays_in_shared_spaces()
    {
        var p = await StartAsync(mysql);
        var admin = await AccountAsync(p, "Kari");
        var family = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new CreateFamily(family, "Familien Berg", admin, "nb")));
        var (main, second) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        await InScopeAsync(p, d => d.Send(new CreateDashboard(main, family, "Gang", admin)));
        await InScopeAsync(p, d => d.Send(new CreateDashboard(second, family, "Familie", admin)));
        var clock = Widget("clock", 0, "{}");
        var messages = Widget("messages", 3, """{"private":true}""");
        var occasions = Widget("occasions", 0, """{"private":true}""");
        var power = Widget("power", 3, """{"area":"NO1","private":false}""");
        await InScopeAsync(p, d => d.Send(new SaveDashboard(family, main, "Gang", [clock, messages], admin)));
        await InScopeAsync(p, d => d.Send(new SaveDashboard(family, second, "Familie", [occasions, power], admin)));

        var (code, token, device) = (PairingCode.New(), SecretToken.New(), Guid.CreateVersion7());
        await InScopeAsync(p, d => d.Send(new StartPairing(Guid.CreateVersion7(), code, token, "test")));
        await InScopeAsync(p, d => d.Send(new ApprovePairing(code, device, family, "Gang", admin)));
        await InScopeAsync(p, d => d.Send(new ChooseDeviceDashboard(family, device, main, admin)));
        await InScopeAsync(p, d => d.Send(new SetDeviceRotation(family, device, [second], 60, admin)));

        var board = (await InScopeAsync(p, d => d.Query<GetDisplayBoard, DisplayBoard?>(new GetDisplayBoard(token))))!;
        Assert.Equal(2, board.Widgets.Count);
        Assert.True(board.Data.ContainsKey(messages.Id));

        await InScopeAsync(p, d => d.Send(new SetDeviceSharedSpace(family, device, true, admin)));
        board = (await InScopeAsync(p, d => d.Query<GetDisplayBoard, DisplayBoard?>(new GetDisplayBoard(token))))!;
        Assert.Equal(clock.Id, Assert.Single(board.Widgets).Id);
        Assert.Equal(power.Id, Assert.Single(Assert.Single(board.Rotation).Widgets).Id);
        Assert.False(board.Data.ContainsKey(messages.Id));
        Assert.False(board.Data.ContainsKey(occasions.Id));
        var listed = Assert.Single(await InScopeAsync(p, d => d.Query<ListFamilyDevices, IReadOnlyList<DeviceView>>(new ListFamilyDevices(family, admin))));
        Assert.True(listed.SharedSpace);

        await InScopeAsync(p, d => d.Send(new SetDeviceSharedSpace(family, device, false, admin)));
        board = (await InScopeAsync(p, d => d.Query<GetDisplayBoard, DisplayBoard?>(new GetDisplayBoard(token))))!;
        Assert.Equal(2, board.Widgets.Count);
    }
}
