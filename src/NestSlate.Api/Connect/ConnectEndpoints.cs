using System.Security.Claims;
using NestSlate.Api.Auth;
using NestSlate.Api.Hosting;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Pairing;

namespace NestSlate.Api.Connect;

/// <summary>A display asks to be connected.</summary>
/// <param name="DeviceInfo">Browser and platform, shown to the approver.</param>
public sealed record StartPairingRequest(string? DeviceInfo);

/// <summary>What a display gets when it asks to be connected.</summary>
/// <param name="SessionId">The pairing session.</param>
/// <param name="Code">The code to show, <c>ABCD-EFGH</c>.</param>
/// <param name="Link">The portal link for the QR code.</param>
/// <param name="Token">The display's device token. It works once a family member approves; keep it secret.</param>
/// <param name="ExpiresAtUtc">When the code stops working; ask again for a new one.</param>
public sealed record PairingStarted(Guid SessionId, string Code, string Link, string Token, DateTime ExpiresAtUtc);

/// <summary>A family member connects the display.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="Name">The display's name.</param>
public sealed record ApprovePairingRequest(Guid FamilyId, string Name);

/// <summary>
/// NestSlate Connect over HTTP. Displays start anonymously and get a code plus their future token; signed-in family
/// members look the code up and approve it. Both sides are rate limited per address against guessing.
/// </summary>
public static class ConnectEndpoints
{
    /// <summary>Maps <c>/api/connect</c>.</summary>
    /// <param name="app">The route builder.</param>
    public static void MapConnectEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/connect");
        group.MapPost("/sessions", Start).RequireRateLimiting(RateLimits.Pairing);
        group.MapGet("/requests/{code}", (string code, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
                d.Query<GetPairingRequest, PairingRequestView>(new GetPairingRequest(code, user.UserId()), ct))
            .RequireAuthorization().RequireRateLimiting(RateLimits.Auth);
        group.MapPost("/requests/{code}/approve", Approve).RequireAuthorization().RequireRateLimiting(RateLimits.Auth);
    }

    private static async Task<PairingStarted> Start(StartPairingRequest? request, IDispatcher d, IClock clock, IConfiguration configuration,
        CancellationToken ct)
    {
        var sessionId = Guid.CreateVersion7();
        var code = PairingCode.New();
        var token = SecretToken.New();
        await d.Send(new StartPairing(sessionId, code, token, request?.DeviceInfo ?? ""), ct);
        var link = $"{(configuration["Portal:Url"] ?? "http://localhost:4200").TrimEnd('/')}/connect/{code}";
        return new PairingStarted(sessionId, code, link, token, clock.UtcNow + Domain.Pairing.PairingSession.Lifetime);
    }

    private static async Task<IResult> Approve(string code, ApprovePairingRequest request, ClaimsPrincipal user, IDispatcher d,
        NewScreenAlert alert, CancellationToken ct)
    {
        var deviceId = Guid.CreateVersion7();
        await d.Send(new ApprovePairing(code, deviceId, request.FamilyId, request.Name ?? "", user.UserId()), ct);
        await alert.SendAsync(request.FamilyId, request.Name ?? "", user.UserId(), ct);
        return Results.Created($"/api/families/{request.FamilyId}/devices/{deviceId}", new { id = deviceId });
    }
}
