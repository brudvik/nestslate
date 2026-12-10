using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Dashboards;
using NestSlate.Application.Devices;
using NestSlate.Application.Display;
using NestSlate.Application.Pairing;
using NestSlate.Application.SmartHome;
using NestSlate.Domain.Common;
using NestSlate.Domain.SmartHome;
using static NestSlate.IntegrationTests.ApplicationHost;

namespace NestSlate.IntegrationTests;

/// <summary>
/// Smart home end to end: only a family administrator connects, the key is stored encrypted and never shown, and a
/// display switches only when allowed, only what its widgets show, and only plain switches.
/// </summary>
/// <param name="mysql">The shared container.</param>
public sealed class MySqlSmartHomeTests(MySqlFixture mysql) : IClassFixture<MySqlFixture>
{
    [Fact]
    public async Task Displays_switch_only_when_allowed_and_only_what_they_show()
    {
        var home = new FakeSmartHome();
        var p = await StartAsync(mysql, s => s.AddSingleton<ISmartHomeGateway>(home));
        var (family, admin, child, _) = await MySqlFamilyContentTests.FamilyAsync(p);

        await Assert.ThrowsAsync<AccessDeniedException>(() => InScopeAsync(p, d =>
            d.Send(new ConfigureSmartHome(family, SmartHomeProvider.Homey, "http://192.168.1.20", FakeSmartHome.Key, child))));
        var wrong = await Assert.ThrowsAsync<DomainException>(() => InScopeAsync(p, d =>
            d.Send(new ConfigureSmartHome(family, SmartHomeProvider.Homey, "http://192.168.1.20", "wrong", admin))));
        Assert.Equal("smarthome.refused", wrong.Code);
        await InScopeAsync(p, d => d.Send(new ConfigureSmartHome(family, SmartHomeProvider.Homey, "http://192.168.1.20/", FakeSmartHome.Key, admin)));
        var connection = Assert.Single(await InScopeAsync(p, d => d.Query<ListSmartHome, IReadOnlyList<SmartHomeConnectionView>>(new ListSmartHome(family, child))));
        Assert.Equal("http://192.168.1.20", connection.BaseUrl);
        var picks = await InScopeAsync(p, d => d.Query<ListSmartHomeEntities, IReadOnlyList<SmartHomeEntityView>>(new ListSmartHomeEntities(family, child)));
        Assert.Contains(picks, e => e.Ref == "homey:lamp:onoff" && e.Switchable);

        var board = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new CreateDashboard(board, family, "Gang", admin)));
        var widget = new WidgetView(Guid.NewGuid(), "smartHome", 0, 0, 3, 2,
            JsonDocument.Parse("""{"entities":["homey:lamp:onoff","homey:lock:locked","homey:temp:measure_temperature"]}""").RootElement.Clone());
        await InScopeAsync(p, d => d.Send(new SaveDashboard(family, board, "Gang", [widget], admin)));
        var (code, token, device) = (PairingCode.New(), SecretToken.New(), Guid.CreateVersion7());
        await InScopeAsync(p, d => d.Send(new StartPairing(Guid.CreateVersion7(), code, token, "test")));
        await InScopeAsync(p, d => d.Send(new ApprovePairing(code, device, family, "Gang", admin)));
        await InScopeAsync(p, d => d.Send(new ChooseDeviceDashboard(family, device, board, admin)));

        var shown = (await InScopeAsync(p, d => d.Query<GetDisplayBoard, DisplayBoard?>(new GetDisplayBoard(token))))!;
        Assert.False(shown.CanControl);
        Assert.Equal(3, shown.Data[widget.Id].Data!.Value.GetProperty("entities").GetArrayLength());
        await Assert.ThrowsAsync<AccessDeniedException>(() => InScopeAsync(p, d => d.Send(new SwitchFromDisplay(token, "homey:lamp:onoff", true))));

        await Assert.ThrowsAsync<AccessDeniedException>(() => InScopeAsync(p, d => d.Send(new SetDeviceSmartHomeControl(family, device, true, child))));
        await InScopeAsync(p, d => d.Send(new SetDeviceSmartHomeControl(family, device, true, admin)));
        Assert.True((await InScopeAsync(p, d => d.Query<GetDisplayBoard, DisplayBoard?>(new GetDisplayBoard(token))))!.CanControl);

        await InScopeAsync(p, d => d.Send(new SwitchFromDisplay(token, "homey:lamp:onoff", true)));
        Assert.Equal(["lamp:onoff=True"], home.Switched);
        await Assert.ThrowsAsync<AccessDeniedException>(() => InScopeAsync(p, d => d.Send(new SwitchFromDisplay(token, "homey:lock:locked", false))));
        await Assert.ThrowsAsync<NotFoundException>(() => InScopeAsync(p, d => d.Send(new SwitchFromDisplay(token, "homey:other:onoff", true))));
        await Assert.ThrowsAsync<AccessDeniedException>(() => InScopeAsync(p, d => d.Send(new SwitchFromDisplay(SecretToken.New(), "homey:lamp:onoff", true))));
        Assert.Single(home.Switched);

        await InScopeAsync(p, d => d.Send(new RemoveSmartHome(family, SmartHomeProvider.Homey, admin)));
        shown = (await InScopeAsync(p, d => d.Query<GetDisplayBoard, DisplayBoard?>(new GetDisplayBoard(token))))!;
        Assert.Equal("smarthome_off", shown.Data[widget.Id].Status);
    }
}
