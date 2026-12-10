using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Dashboards;
using NestSlate.Application.Devices;
using NestSlate.Application.Display;
using NestSlate.Application.Families;
using NestSlate.Application.Invitations;
using NestSlate.Application.Pairing;
using NestSlate.Domain.Common;
using NestSlate.Domain.Families;
using NestSlate.Domain.Invitations;
using static NestSlate.IntegrationTests.ApplicationHost;

namespace NestSlate.IntegrationTests;

/// <summary>NestSlate Studio through the real handlers on MySQL 8.4: build a board, show it on a display, change it.</summary>
/// <param name="mysql">The shared container.</param>
public sealed class MySqlStudioFlowTests(MySqlFixture mysql) : IClassFixture<MySqlFixture>
{
    private static WidgetView Clock(int x, int y) =>
        new(Guid.NewGuid(), "clock", x, y, 3, 2, JsonDocument.Parse("""{"showSeconds":true}""").RootElement.Clone());

    private static async Task<(Guid Family, Guid Admin, Guid Member)> FamilyAsync(IServiceProvider p)
    {
        var admin = await AccountAsync(p, "Kari");
        var member = await AccountAsync(p, "Ola");
        var family = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new CreateFamily(family, "Familien Berg", admin, "nb")));
        var invitation = SecretToken.New();
        await InScopeAsync(p, d => d.Send(new CreateInvitation(Guid.CreateVersion7(), InvitationPurpose.FamilyMember, family,
            FamilyRole.Member, invitation, null, null, admin)));
        await InScopeAsync(p, d => d.Send(new AcceptInvitation(invitation, member)));
        return (family, admin, member);
    }

    private static async Task<(Guid Device, string Token)> DisplayAsync(IServiceProvider p, Guid family, Guid by)
    {
        var (code, token, device) = (PairingCode.New(), SecretToken.New(), Guid.CreateVersion7());
        await InScopeAsync(p, d => d.Send(new StartPairing(Guid.CreateVersion7(), code, token, "test")));
        await InScopeAsync(p, d => d.Send(new ApprovePairing(code, device, family, "Kjøkken", by)));
        return (device, token);
    }

    /// <summary>Build, show, change and delete: the display follows every step and is told each time.</summary>
    [Fact]
    public async Task Board_reaches_the_display()
    {
        var p = await StartAsync(mysql);
        var (family, admin, member) = await FamilyAsync(p);
        var (device, token) = await DisplayAsync(p, family, member);
        var notifier = p.GetRequiredService<RecordingDisplayNotifier>();

        var board = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new CreateDashboard(board, family, "Kjøkken", admin)));
        await InScopeAsync(p, d => d.Send(new SaveDashboard(family, board, "Kjøkkentavla", [Clock(0, 0), Clock(3, 0)], admin)));

        var details = await InScopeAsync(p, d => d.Query<GetDashboard, DashboardDetails>(new GetDashboard(family, board, member)));
        Assert.Equal(("Kjøkkentavla", 2, false), (details.Name, details.Widgets.Count, details.CanEdit));
        Assert.True(details.Widgets[0].Settings.GetProperty("showSeconds").GetBoolean());

        Assert.Null(await InScopeAsync(p, d => d.Query<GetDisplayBoard, DisplayBoard?>(new GetDisplayBoard(token))));
        await InScopeAsync(p, d => d.Send(new ChooseDeviceDashboard(family, device, board, member))); // a member's own display
        Assert.Contains($"board:{device}", notifier.Sent);
        var shown = await InScopeAsync(p, d => d.Query<GetDisplayBoard, DisplayBoard?>(new GetDisplayBoard(token)));
        Assert.Equal(2, shown!.Widgets.Count);

        var summary = Assert.Single(await InScopeAsync(p, d => d.Query<ListDashboards, IReadOnlyList<DashboardSummary>>(new ListDashboards(family, member))));
        Assert.Equal((2, 1), (summary.WidgetCount, summary.DeviceCount));

        notifier.Sent.Clear();
        await InScopeAsync(p, d => d.Send(new SaveDashboard(family, board, "Kjøkkentavla", [Clock(0, 0)], admin)));
        Assert.Contains($"board:{device}", notifier.Sent);

        await InScopeAsync(p, d => d.Send(new DeleteDashboard(family, board, admin)));
        Assert.Null(await InScopeAsync(p, d => d.Query<GetDisplayBoard, DisplayBoard?>(new GetDisplayBoard(token))));
        Assert.Equal(DisplayState.Paired, (await InScopeAsync(p, d => d.Query<GetDisplayStatus, DisplayStatus>(new GetDisplayStatus(token)))).State);
    }

    /// <summary>Other layouts are stored and reach the display with data for their widgets; leaving them out keeps them.</summary>
    [Fact]
    public async Task Layouts_for_parts_of_the_day_reach_the_display()
    {
        var p = await StartAsync(mysql);
        var (family, admin, member) = await FamilyAsync(p);
        var (device, token) = await DisplayAsync(p, family, member);
        var board = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new CreateDashboard(board, family, "Kjøkken", admin)));
        var power = new WidgetView(Guid.NewGuid(), "power", 0, 0, 4, 3, JsonDocument.Parse("""{"area":"NO1"}""").RootElement.Clone());
        var evening = new LayoutView(Guid.NewGuid(), "Kveld", 17 * 60, 22 * 60, [power]);
        await InScopeAsync(p, d => d.Send(new SaveDashboard(family, board, "Kjøkken", [Clock(0, 0)], admin, [evening])));
        await InScopeAsync(p, d => d.Send(new ChooseDeviceDashboard(family, device, board, member)));

        var shown = await InScopeAsync(p, d => d.Query<GetDisplayBoard, DisplayBoard?>(new GetDisplayBoard(token)));
        var layout = Assert.Single(shown!.Layouts);
        Assert.Equal(("Kveld", 17 * 60, 22 * 60), (layout.Name, layout.StartMinute, layout.EndMinute));
        Assert.True(shown.Data.ContainsKey(power.Id));

        await InScopeAsync(p, d => d.Send(new SaveDashboard(family, board, "Kjøkken", [Clock(0, 0)], admin)));
        var details = await InScopeAsync(p, d => d.Query<GetDashboard, DashboardDetails>(new GetDashboard(family, board, member)));
        Assert.Equal("power", Assert.Single(Assert.Single(details.Layouts).Widgets).Kind);
        await InScopeAsync(p, d => d.Send(new SaveDashboard(family, board, "Kjøkken", [Clock(0, 0)], admin, [])));
        Assert.Empty((await InScopeAsync(p, d => d.Query<GetDashboard, DashboardDetails>(new GetDashboard(family, board, member)))).Layouts);
    }

    /// <summary>A display can have its own name, language and time zone; it is told, and others cannot change it.</summary>
    [Fact]
    public async Task Display_gets_its_own_language_and_time_zone()
    {
        var p = await StartAsync(mysql);
        var (family, admin, member) = await FamilyAsync(p);
        var (device, token) = await DisplayAsync(p, family, admin);
        var notifier = p.GetRequiredService<RecordingDisplayNotifier>();

        await Assert.ThrowsAsync<AccessDeniedException>(() => InScopeAsync(p, d => d.Send(new ConfigureDevice(family, device, "Hytta", "en", null, member))));
        await InScopeAsync(p, d => d.Send(new ConfigureDevice(family, device, "Hytta", "en", "Europe/Madrid", admin)));
        Assert.Contains($"board:{device}", notifier.Sent);

        var status = await InScopeAsync(p, d => d.Query<GetDisplayStatus, DisplayStatus>(new GetDisplayStatus(token)));
        Assert.Equal(("Hytta", "en", "Europe/Madrid"), (status.DeviceName, status.Locale, status.TimeZone));
        var listed = Assert.Single(await InScopeAsync(p, d => d.Query<ListFamilyDevices, IReadOnlyList<DeviceView>>(new ListFamilyDevices(family, admin))));
        Assert.Equal(("en", "Europe/Madrid"), (listed.Locale, listed.TimeZone));

        await InScopeAsync(p, d => d.Send(new ConfigureDevice(family, device, "Hytta", null, null, admin)));
        status = await InScopeAsync(p, d => d.Query<GetDisplayStatus, DisplayStatus>(new GetDisplayStatus(token)));
        Assert.Equal(("nb", "Europe/Oslo"), (status.Locale, status.TimeZone)); // the family's again
    }

    /// <summary>Members cannot build boards; a board from another family cannot be shown; layout rules hold.</summary>
    [Fact]
    public async Task Access_and_layout_rules_hold()
    {
        var p = await StartAsync(mysql);
        var (family, admin, member) = await FamilyAsync(p);
        var (other, otherAdmin, _) = await FamilyAsync(p);
        var (device, _) = await DisplayAsync(p, family, admin);

        await Assert.ThrowsAsync<AccessDeniedException>(() => InScopeAsync(p, d => d.Send(new CreateDashboard(Guid.CreateVersion7(), family, "Nei", member))));
        await Assert.ThrowsAsync<AccessDeniedException>(() => InScopeAsync(p, d => d.Send(new ChooseDeviceDashboard(family, device, null, member))));

        var foreign = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new CreateDashboard(foreign, other, "Andres", otherAdmin)));
        await Assert.ThrowsAsync<NotFoundException>(() => InScopeAsync(p, d => d.Send(new ChooseDeviceDashboard(family, device, foreign, admin))));
        await Assert.ThrowsAsync<NotFoundException>(() => InScopeAsync(p, d => d.Query<GetDashboard, DashboardDetails>(new GetDashboard(family, foreign, admin))));

        var board = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new CreateDashboard(board, family, "Kjøkken", admin)));
        var overlap = await Assert.ThrowsAsync<DomainException>(() => InScopeAsync(p, d => d.Send(new SaveDashboard(family, board, "Kjøkken", [Clock(0, 0), Clock(2, 1)], admin))));
        Assert.Equal("dashboard.overlap", overlap.Code);
    }
}
