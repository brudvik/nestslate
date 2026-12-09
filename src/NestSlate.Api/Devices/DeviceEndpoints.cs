using System.Security.Claims;
using NestSlate.Api.Auth;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Devices;

namespace NestSlate.Api.Devices;

/// <summary>A family's connected displays: list and revoke. Who may revoke what is decided in the handler.</summary>
public static class DeviceEndpoints
{
    /// <summary>Maps <c>/api/families/{familyId}/devices</c>.</summary>
    /// <param name="app">The route builder.</param>
    public static void MapDeviceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/families/{familyId:guid}/devices").RequireAuthorization();
        group.MapGet("/", (Guid familyId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
            d.Query<ListFamilyDevices, IReadOnlyList<DeviceView>>(new ListFamilyDevices(familyId, user.UserId()), ct));
        group.MapDelete("/{deviceId:guid}", async (Guid familyId, Guid deviceId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new RevokeDevice(familyId, deviceId, user.UserId()), ct);
            return Results.NoContent();
        });
    }
}
