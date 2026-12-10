using Microsoft.Extensions.DependencyInjection;
using NestSlate.Application.Abstractions;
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

/// <summary>NestSlate Connect through the real handlers on MySQL 8.4: pair, see, revoke, and who may do what.</summary>
/// <param name="mysql">The shared container.</param>
public sealed class MySqlConnectFlowTests(MySqlFixture mysql) : IClassFixture<MySqlFixture>
{
    private static Task<DisplayStatus> StatusAsync(IServiceProvider p, string token) =>
        InScopeAsync(p, d => d.Query<GetDisplayStatus, DisplayStatus>(new GetDisplayStatus(token)));

    private static async Task<(string Code, string Token, Guid Session)> StartPairingAsync(IServiceProvider p)
    {
        var (session, code, token) = (Guid.CreateVersion7(), PairingCode.New(), SecretToken.New());
        await InScopeAsync(p, d => d.Send(new StartPairing(session, code, token, "Chrome on Android")));
        return (code, token, session);
    }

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

    /// <summary>A member approves the code; the display's own token then works, until it is revoked.</summary>
    [Fact]
    public async Task Pair_show_and_revoke()
    {
        var p = await StartAsync(mysql);
        var (family, admin, member) = await FamilyAsync(p);
        var (code, token, session) = await StartPairingAsync(p);
        Assert.Equal(DisplayState.Pairing, (await StatusAsync(p, token)).State);

        var request = await InScopeAsync(p, d => d.Query<GetPairingRequest, PairingRequestView>(new GetPairingRequest(code.ToLowerInvariant().Replace("-", " "), member)));
        Assert.Equal(code, request.Code);
        Assert.Equal("Chrome on Android", request.DeviceInfo);
        Assert.Null(request.Problem);
        Assert.Equal("Familien Berg", Assert.Single(request.Families).Name);

        var deviceId = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new ApprovePairing(code, deviceId, family, "Kjøkken", member)));
        var notifier = p.GetRequiredService<RecordingDisplayNotifier>();
        Assert.Contains($"paired:{session}", notifier.Sent);

        var status = await StatusAsync(p, token);
        Assert.Equal(new DisplayStatus(DisplayState.Paired, DeviceId: deviceId, DeviceName: "Kjøkken", FamilyName: "Familien Berg",
            Locale: "nb", TimeZone: "Europe/Oslo", Night: new NightView(NestSlate.Domain.Devices.NightMode.Off, 22 * 60, 6 * 60)), status);

        var again = await Assert.ThrowsAsync<DomainException>(() => InScopeAsync(p, d => d.Send(new ApprovePairing(code, Guid.CreateVersion7(), family, "Igjen", admin))));
        Assert.Equal("pairing.used", again.Code);

        var devices = await InScopeAsync(p, d => d.Query<ListFamilyDevices, IReadOnlyList<DeviceView>>(new ListFamilyDevices(family, admin)));
        var view = Assert.Single(devices);
        Assert.Equal(("Kjøkken", "Ola", true), (view.Name, view.PairedBy, view.CanRevoke));

        await InScopeAsync(p, d => d.Send(new RevokeDevice(family, deviceId, admin)));
        Assert.Contains($"revoked:{deviceId}", notifier.Sent);
        Assert.Equal(DisplayState.Revoked, (await StatusAsync(p, token)).State);
        Assert.Empty(await InScopeAsync(p, d => d.Query<ListFamilyDevices, IReadOnlyList<DeviceView>>(new ListFamilyDevices(family, admin))));
    }

    /// <summary>A new token works at once; the old one works until the new one is used, then never again.</summary>
    [Fact]
    public async Task Token_renewal_retires_the_old_token_once_the_new_one_is_used()
    {
        var p = await StartAsync(mysql);
        var (family, _, member) = await FamilyAsync(p);
        var (code, token, _) = await StartPairingAsync(p);
        var deviceId = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new ApprovePairing(code, deviceId, family, "Gang", member)));
        Assert.False((await StatusAsync(p, token)).TokenDue);

        var fresh = SecretToken.New();
        await InScopeAsync(p, d => d.Send(new RenewDeviceToken(token, fresh)));
        Assert.Equal(DisplayState.Paired, (await StatusAsync(p, token)).State);
        Assert.Equal(DisplayState.Paired, (await StatusAsync(p, fresh)).State);

        await InScopeAsync(p, d => d.Send(new TouchDevice(deviceId, fresh)));
        // The old token now only matches its used pairing session: refused like a revoked screen.
        Assert.Equal(DisplayState.Revoked, (await StatusAsync(p, token)).State);
        await Assert.ThrowsAsync<AccessDeniedException>(() => InScopeAsync(p, d => d.Query<GetDisplayBoard, DisplayBoard?>(new GetDisplayBoard(token))));
        Assert.Equal(DisplayState.Paired, (await StatusAsync(p, fresh)).State);
        await Assert.ThrowsAsync<AccessDeniedException>(() => InScopeAsync(p, d => d.Send(new RenewDeviceToken(token, SecretToken.New()))));
    }

    /// <summary>Members revoke only their own displays; outsiders cannot connect to or see a family's displays.</summary>
    [Fact]
    public async Task Access_rules_hold()
    {
        var p = await StartAsync(mysql);
        var (family, admin, member) = await FamilyAsync(p);
        var stranger = await AccountAsync(p, "Fremmed");
        var (code, _, _) = await StartPairingAsync(p);

        await Assert.ThrowsAsync<NotFoundException>(() => InScopeAsync(p, d => d.Send(new ApprovePairing(code, Guid.CreateVersion7(), family, "Gang", stranger))));
        var deviceId = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new ApprovePairing(code, deviceId, family, "Gang", admin)));

        var asMember = Assert.Single(await InScopeAsync(p, d => d.Query<ListFamilyDevices, IReadOnlyList<DeviceView>>(new ListFamilyDevices(family, member))));
        Assert.False(asMember.CanRevoke);
        await Assert.ThrowsAsync<AccessDeniedException>(() => InScopeAsync(p, d => d.Send(new RevokeDevice(family, deviceId, member))));
        await Assert.ThrowsAsync<NotFoundException>(() => InScopeAsync(p, d => d.Query<ListFamilyDevices, IReadOnlyList<DeviceView>>(new ListFamilyDevices(family, stranger))));
        await Assert.ThrowsAsync<NotFoundException>(() => InScopeAsync(p, d => d.Query<GetPairingRequest, PairingRequestView>(new GetPairingRequest("2222-2222", member))));
        Assert.Equal(DisplayState.Unknown, (await StatusAsync(p, SecretToken.New())).State);
    }
}
