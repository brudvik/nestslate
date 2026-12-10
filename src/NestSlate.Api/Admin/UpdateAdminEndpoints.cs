using System.Reflection;
using System.Security.Claims;
using NestSlate.Api.Auth;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Platform;
using NestSlate.Infrastructure.Identity;

namespace NestSlate.Api.Admin;

/// <summary>The release a site administrator chose to install.</summary>
/// <param name="Version">As shown in Admin, for example <c>1.4.0</c>.</param>
public sealed record InstallUpdateRequest(string? Version);

/// <summary>
/// Updates in Admin (<c>/api/admin/updates</c>), site administrators only. NestSlate never replaces its own files: it
/// asks the updater, a separate service, and shows what it reports.
/// </summary>
public static class UpdateAdminEndpoints
{
    /// <summary>The release this server runs, from the build (<c>0.0.0</c> for a development build).</summary>
    public static string Running { get; } =
        Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";

    /// <summary>Maps the endpoints.</summary>
    /// <param name="app">The route builder.</param>
    public static void MapUpdateAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/updates").RequireAuthorization(AuthClaims.SiteAdminPolicy);
        group.MapGet("/", (IDispatcher d, CancellationToken ct) => d.Query<GetUpdateStatus, UpdateView>(new GetUpdateStatus(Running), ct));
        group.MapPost("/check", async (ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new RequestUpdate(false, null, Running, user.UserId()), ct);
            return Results.Accepted();
        });
        group.MapPost("/install", async (InstallUpdateRequest r, ClaimsPrincipal user, IDispatcher d, ILogger<InstallUpdateRequest> log,
            CancellationToken ct) =>
        {
            await d.Send(new RequestUpdate(true, r.Version, Running, user.UserId()), ct);
            log.LogWarning("Site administrator {UserId} asked to update NestSlate from {Running} to {Version}.", user.UserId(), Running, r.Version);
            return Results.Accepted();
        });
    }
}
