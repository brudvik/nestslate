using System.Security.Claims;
using NestSlate.Api.Auth;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Devices;
using NestSlate.Domain.Devices;

namespace NestSlate.Api.Devices;

/// <summary>Chooses the board a display shows.</summary>
/// <param name="DashboardId">A board in the family, or <c>null</c> for none.</param>
public sealed record ChooseDashboardRequest(Guid? DashboardId);

/// <summary>Renames a display and sets its own language and time zone.</summary>
/// <param name="Name">The new name.</param>
/// <param name="Locale"><c>nb</c>, <c>en</c>, or <c>null</c> for the family's.</param>
/// <param name="TimeZone">An IANA time zone, or <c>null</c> for the family's.</param>
public sealed record ConfigureDeviceRequest(string Name, string? Locale, string? TimeZone);

/// <summary>Sets what a display does at night.</summary>
/// <param name="Mode">Off, dim or clock.</param>
/// <param name="StartMinute">Night starts, minutes after midnight.</param>
/// <param name="EndMinute">Night ends, minutes after midnight.</param>
public sealed record SetNightRequest(NightMode Mode, int StartMinute, int EndMinute);

/// <summary>The boards that take turns with a display's main board.</summary>
/// <param name="Boards">The other boards, in order; empty shows the main board only.</param>
/// <param name="Seconds">How long each board stays on screen.</param>
public sealed record SetRotationRequest(IReadOnlyList<Guid>? Boards, int Seconds);

/// <summary>Whether a display stands where guests see it.</summary>
/// <param name="Shared">When true, widgets marked private are hidden on it.</param>
public sealed record SetSharedSpaceRequest(bool Shared);

/// <summary>Whether people at a display may switch things in the smart home.</summary>
/// <param name="Allow">Whether they may.</param>
public sealed record SetControlRequest(bool Allow);

/// <summary>A family's connected displays: list, rename, set language and time zone, choose board and revoke. Who may revoke what is decided in the handler.</summary>
public static class DeviceEndpoints
{
    /// <summary>Maps <c>/api/families/{familyId}/devices</c>.</summary>
    /// <param name="app">The route builder.</param>
    public static void MapDeviceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/families/{familyId:guid}/devices").RequireAuthorization();
        group.MapGet("/", (Guid familyId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
            d.Query<ListFamilyDevices, IReadOnlyList<DeviceView>>(new ListFamilyDevices(familyId, user.UserId()), ct));
        group.MapPut("/{deviceId:guid}/dashboard", async (Guid familyId, Guid deviceId, ChooseDashboardRequest r, ClaimsPrincipal user,
            IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new ChooseDeviceDashboard(familyId, deviceId, r.DashboardId, user.UserId()), ct);
            return Results.NoContent();
        });
        group.MapPut("/{deviceId:guid}", async (Guid familyId, Guid deviceId, ConfigureDeviceRequest r, ClaimsPrincipal user,
            IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new ConfigureDevice(familyId, deviceId, r.Name, r.Locale, r.TimeZone, user.UserId()), ct);
            return Results.NoContent();
        });
        group.MapPut("/{deviceId:guid}/night", async (Guid familyId, Guid deviceId, SetNightRequest r, ClaimsPrincipal user,
            IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new SetDeviceNight(familyId, deviceId, r.Mode, r.StartMinute, r.EndMinute, user.UserId()), ct);
            return Results.NoContent();
        });
        group.MapPut("/{deviceId:guid}/rotation", async (Guid familyId, Guid deviceId, SetRotationRequest r, ClaimsPrincipal user,
            IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new SetDeviceRotation(familyId, deviceId, r.Boards ?? [], r.Seconds, user.UserId()), ct);
            return Results.NoContent();
        });
        group.MapPut("/{deviceId:guid}/shared", async (Guid familyId, Guid deviceId, SetSharedSpaceRequest r, ClaimsPrincipal user,
            IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new SetDeviceSharedSpace(familyId, deviceId, r.Shared, user.UserId()), ct);
            return Results.NoContent();
        });
        group.MapPut("/{deviceId:guid}/control", async (Guid familyId, Guid deviceId, SetControlRequest r, ClaimsPrincipal user,
            IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new SetDeviceSmartHomeControl(familyId, deviceId, r.Allow, user.UserId()), ct);
            return Results.NoContent();
        });
        group.MapDelete("/{deviceId:guid}", async (Guid familyId, Guid deviceId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new RevokeDevice(familyId, deviceId, user.UserId()), ct);
            return Results.NoContent();
        });
    }
}
