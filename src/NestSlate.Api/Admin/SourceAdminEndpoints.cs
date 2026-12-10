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

/// <summary>New rates for strømstøtte and Norgespris, NOK per kWh without VAT.</summary>
/// <param name="SupportThresholdNok">Strømstøtte threshold.</param>
/// <param name="SupportPercent">Share above the threshold the state pays, 0–100.</param>
/// <param name="NorgesprisNok">Norgespris.</param>
public sealed record PowerRatesRequest(decimal SupportThresholdNok, int SupportPercent, decimal NorgesprisNok);

/// <summary>The Min Renovasjon key from Norkart; empty clears it.</summary>
/// <param name="Key">The key.</param>
public sealed record WasteKeyRequest(string? Key);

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
        group.MapPut("/waste-key", async (WasteKeyRequest r, ClaimsPrincipal user, IDispatcher d, ILogger<WasteKeyRequest> log, CancellationToken ct) =>
        {
            await d.Send(new ConfigureWasteKey(r.Key, user.UserId()), ct);
            // Who and whether, never the key.
            log.LogInformation("Site administrator {UserId} {Change} the Min Renovasjon key.", user.UserId(),
                string.IsNullOrWhiteSpace(r.Key) ? "cleared" : "set");
            return Results.NoContent();
        });
        group.MapPut("/power-rates", async (PowerRatesRequest r, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new ConfigurePowerRates(r.SupportThresholdNok, r.SupportPercent, r.NorgesprisNok, user.UserId()), ct);
            return Results.NoContent();
        });
    }
}
