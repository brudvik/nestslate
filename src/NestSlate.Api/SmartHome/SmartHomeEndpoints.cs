using System.Security.Claims;
using NestSlate.Api.Auth;
using NestSlate.Api.Display;
using NestSlate.Api.Hosting;
using NestSlate.Application.Abstractions;
using NestSlate.Application.SmartHome;
using NestSlate.Domain.SmartHome;

namespace NestSlate.Api.SmartHome;

/// <summary>A connection to set up: where the system answers and, when new or changed, its key.</summary>
/// <param name="BaseUrl">Such as <c>http://192.168.1.20</c>.</param>
/// <param name="Token">The API key or token; empty keeps the one saved.</param>
public sealed record ConfigureSmartHomeRequest(string BaseUrl, string? Token);

/// <summary>A switch from a display.</summary>
/// <param name="Ref">The entity, as in the widget's data.</param>
/// <param name="On">On or off.</param>
public sealed record SwitchRequest(string Ref, bool On);

/// <summary>
/// Smart home: family administrators connect Homey or Home Assistant; members choose what widgets show; displays a
/// family administrator has allowed may switch lights and plugs.
/// </summary>
public static class SmartHomeEndpoints
{
    /// <summary>Maps <c>/api/families/{familyId}/smarthome</c> and <c>/api/display/smarthome/switch</c>.</summary>
    /// <param name="app">The endpoint builder.</param>
    public static void MapSmartHomeEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/families/{familyId:guid}/smarthome").RequireAuthorization();
        group.MapGet("/", (Guid familyId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
            d.Query<ListSmartHome, IReadOnlyList<SmartHomeConnectionView>>(new ListSmartHome(familyId, user.UserId()), ct));
        group.MapGet("/entities", (Guid familyId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
            d.Query<ListSmartHomeEntities, IReadOnlyList<SmartHomeEntityView>>(new ListSmartHomeEntities(familyId, user.UserId()), ct));
        group.MapPut("/{provider}", async (Guid familyId, SmartHomeProvider provider, ConfigureSmartHomeRequest r, ClaimsPrincipal user,
            IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new ConfigureSmartHome(familyId, provider, r.BaseUrl, r.Token, user.UserId()), ct);
            return Results.NoContent();
        }).RequireRateLimiting(RateLimits.SmartHome);
        group.MapDelete("/{provider}", async (Guid familyId, SmartHomeProvider provider, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new RemoveSmartHome(familyId, provider, user.UserId()), ct);
            return Results.NoContent();
        });

        app.MapPost("/api/display/smarthome/switch", async (SwitchRequest r, HttpRequest request, IDispatcher d, CancellationToken ct) =>
        {
            try
            {
                await d.Send(new SwitchFromDisplay(DisplayEndpoints.BearerToken(request), r.Ref ?? "", r.On), ct);
                return Results.NoContent();
            }
            catch (AccessDeniedException)
            {
                return Results.Forbid();
            }
        }).RequireRateLimiting(RateLimits.SmartHome);
    }
}
