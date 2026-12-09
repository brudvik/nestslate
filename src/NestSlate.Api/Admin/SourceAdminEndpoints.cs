using System.Security.Claims;
using NestSlate.Api.Auth;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Platform;
using NestSlate.Infrastructure.Identity;

namespace NestSlate.Api.Admin;

/// <summary>Saves the platform's source settings.</summary>
/// <param name="MetContact">E-mail or http(s) address MET Norway can reach the operator at; empty turns weather off.</param>
/// <param name="EnturClientName">Entur client name (<c>company-application</c>); empty turns transit off.</param>
public sealed record SourceSettingsRequest(string? MetContact, string? EnturClientName);

/// <summary>
/// Source settings in NestSlate Admin (site administrator only). Whoever runs an installation answers for its traffic
/// to MET Norway and Entur, so the contact and client name are theirs to set; weather and transit stay off until they are.
/// </summary>
public static class SourceAdminEndpoints
{
    /// <summary>Maps <c>/api/admin/sources</c>.</summary>
    /// <param name="app">The route builder.</param>
    public static void MapSourceAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/sources").RequireAuthorization(AuthClaims.SiteAdminPolicy);
        group.MapGet("/", (IDispatcher d, CancellationToken ct) => d.Query<GetSourceSettings, SourceSettingsView>(new GetSourceSettings(), ct));
        group.MapPut("/", async (SourceSettingsRequest r, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new ConfigureSources(r.MetContact, r.EnturClientName, user.UserId()), ct);
            return Results.NoContent();
        });
    }
}
