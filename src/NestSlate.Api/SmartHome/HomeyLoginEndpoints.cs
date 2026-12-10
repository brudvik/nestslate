using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using NestSlate.Api.Auth;
using NestSlate.Api.Hosting;
using NestSlate.Application.Abstractions;
using NestSlate.Application.SmartHome;

namespace NestSlate.Api.SmartHome;

/// <summary>What a family administrator enters to sign in to Athom for a Homey without local API keys.</summary>
/// <param name="BaseUrl">The Homey's address on the home network.</param>
/// <param name="ClientId">The API client made in Homey Developer Tools.</param>
/// <param name="ClientSecret">Its secret.</param>
/// <param name="RedirectUri">The callback registered on the client (the portal's own page).</param>
public sealed record HomeyLoginRequest(string BaseUrl, string ClientId, string ClientSecret, string RedirectUri);

/// <summary>What Athom sent back to the portal's callback page.</summary>
/// <param name="Code">The code.</param>
/// <param name="State">The state, which must match.</param>
public sealed record HomeyCallbackRequest(string Code, string State);

/// <summary>
/// Athom sign-in for Homey, in two steps. <c>start</c> checks the input and keeps it, with a random state, in an
/// encrypted, HttpOnly cookie that lives ten minutes and is sent only to <c>finish</c>; the client secret is never in
/// an address. <c>finish</c> takes the code from the portal's callback page, checks the state and that the same member
/// is signed in, and connects. Nothing is kept on the server between the two.
/// </summary>
public static class HomeyLoginEndpoints
{
    private const string Cookie = "ns_homey_login";
    private const string CookiePath = "/api/smarthome/homey";
    private const string Purpose = "smarthome-login";
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    private sealed record Pending(Guid FamilyId, Guid ActorId, string BaseUrl, string ClientId, string ClientSecret, string RedirectUri,
        string State, DateTime ExpiresAtUtc);

    /// <summary>Maps <c>/api/families/{familyId}/smarthome/homey/login</c> and <c>/api/smarthome/homey/finish</c>.</summary>
    /// <param name="app">The endpoint builder.</param>
    public static void MapHomeyLoginEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/families/{familyId:guid}/smarthome/homey/login", async (Guid familyId, HomeyLoginRequest r, ClaimsPrincipal user,
            HttpContext http, IDispatcher d, ISecretProtector protector, TimeProvider time, CancellationToken ct) =>
        {
            var state = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
            var url = await d.Query<PrepareHomeyLogin, string>(new PrepareHomeyLogin(familyId, r.BaseUrl ?? "", r.ClientId ?? "", r.RedirectUri ?? "", state,
                user.UserId()), ct);
            if (string.IsNullOrWhiteSpace(r.ClientSecret) || r.ClientSecret.Length > 200)
                return Results.BadRequest(new { code = "smarthome.invalid_client" });
            var pending = new Pending(familyId, user.UserId(), r.BaseUrl!, r.ClientId!.Trim(), r.ClientSecret.Trim(), r.RedirectUri!, state,
                time.GetUtcNow().UtcDateTime + Lifetime);
            http.Response.Cookies.Append(Cookie, protector.Protect(Purpose, JsonSerializer.Serialize(pending)), new CookieOptions
            {
                HttpOnly = true, Secure = http.Request.IsHttps, SameSite = SameSiteMode.Lax, Path = CookiePath, MaxAge = Lifetime, IsEssential = true,
            });
            return Results.Ok(new { url });
        }).RequireAuthorization().RequireRateLimiting(RateLimits.SmartHome);

        app.MapPost("/api/smarthome/homey/finish", async (HomeyCallbackRequest r, ClaimsPrincipal user, HttpContext http, IDispatcher d,
            ISecretProtector protector, TimeProvider time, CancellationToken ct) =>
        {
            var pending = Read(http, protector);
            http.Response.Cookies.Delete(Cookie, new CookieOptions { Path = CookiePath });
            if (pending is null || pending.ExpiresAtUtc < time.GetUtcNow().UtcDateTime || pending.ActorId != user.UserId()
                || !CryptographicOperations.FixedTimeEquals(System.Text.Encoding.UTF8.GetBytes(pending.State), System.Text.Encoding.UTF8.GetBytes(r.State ?? "")))
                return Results.BadRequest(new { code = "smarthome.login_expired" });
            await d.Send(new ConnectHomeyAccount(pending.FamilyId, pending.BaseUrl, pending.ClientId, pending.ClientSecret, r.Code ?? "",
                pending.RedirectUri, pending.ActorId), ct);
            return Results.Ok(new { familyId = pending.FamilyId });
        }).RequireAuthorization().RequireRateLimiting(RateLimits.SmartHome);
    }

    private static Pending? Read(HttpContext http, ISecretProtector protector)
    {
        if (!http.Request.Cookies.TryGetValue(Cookie, out var value)) return null;
        try
        {
            return JsonSerializer.Deserialize<Pending>(protector.Unprotect(Purpose, value));
        }
        catch (Exception e) when (e is JsonException or CryptographicException or FormatException)
        {
            return null;
        }
    }
}
