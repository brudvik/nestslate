using System.Security.Claims;
using NestSlate.Api.Auth;
using NestSlate.Api.Hosting;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Platform;
using NestSlate.Application.Sources;
using NestSlate.Domain.Sources;
using NestSlate.Sources;

namespace NestSlate.Api.Sources;

/// <summary>Adds an ICS source to a family.</summary>
/// <param name="Kind">Calendar or waste.</param>
/// <param name="Name">Name shown in Studio.</param>
/// <param name="Url">The ICS link; stored encrypted and never shown again.</param>
public sealed record AddSourceRequest(SourceKind Kind, string Name, string Url);

/// <summary>A Min Renovasjon address chosen from the address search.</summary>
/// <param name="Name">The name the family sees.</param>
/// <param name="Municipality">Kommunenummer.</param>
/// <param name="StreetName">Adressenavn.</param>
/// <param name="StreetCode">Adressekode.</param>
/// <param name="HouseNumber">Husnummer.</param>
public sealed record AddWasteAddressRequest(string Name, string Municipality, string StreetName, int StreetCode, int HouseNumber);

/// <summary>Whether weather is available on this installation, for Studio.</summary>
/// <param name="WeatherEnabled">The site administrator has set the MET contact.</param>
/// <param name="TransitEnabled">The site administrator has set the Entur client name.</param>
/// <param name="WasteEnabled">The site administrator has set a Min Renovasjon key.</param>
public sealed record SourceStatusView(bool WeatherEnabled, bool TransitEnabled, bool WasteEnabled);

/// <summary>
/// A family's sources (members list, administrators add and delete; the link is never returned) and the place search
/// for the weather widget and the stop search for the transit widget, proxied so browsers do not call Kartverket or
/// Entur themselves.
/// </summary>
public static class SourceEndpoints
{
    /// <summary>Maps <c>/api/families/{familyId}/sources</c>, <c>/api/places</c> and <c>/api/stops</c>.</summary>
    /// <param name="app">The route builder.</param>
    public static void MapSourceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/families/{familyId:guid}/sources").RequireAuthorization();
        group.MapGet("/", (Guid familyId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
            d.Query<ListFamilySources, IReadOnlyList<FamilySourceView>>(new ListFamilySources(familyId, user.UserId()), ct));
        group.MapPost("/", async (Guid familyId, AddSourceRequest r, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            var id = Guid.CreateVersion7();
            await d.Send(new AddFamilySource(id, familyId, r.Kind, r.Name, r.Url, user.UserId()), ct);
            return Results.Ok(new { id });
        });
        group.MapPost("/min-renovasjon", async (Guid familyId, AddWasteAddressRequest r, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            var id = Guid.CreateVersion7();
            await d.Send(new AddWasteAddress(id, familyId, r.Name, r.Municipality, r.StreetName, r.StreetCode, r.HouseNumber, user.UserId()), ct);
            return Results.Ok(new { id });
        });
        group.MapDelete("/{sourceId:guid}", async (Guid familyId, Guid sourceId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new DeleteFamilySource(familyId, sourceId, user.UserId()), ct);
            return Results.NoContent();
        });

        app.MapGet("/api/sources/status", async (IDispatcher d, CancellationToken ct) =>
        {
            var s = await d.Query<GetSourceSettings, SourceSettingsView>(new GetSourceSettings(), ct);
            return new SourceStatusView(s.MetContact is not null, s.EnturClientName is not null, s.WasteKeySet);
        }).RequireAuthorization();

        app.MapGet("/api/stops", async (string? q, Entur entur, IDispatcher d, CancellationToken ct) =>
        {
            var client = (await d.Query<GetSourceSettings, SourceSettingsView>(new GetSourceSettings(), ct)).EnturClientName;
            if (client is null) return ApiError.BadRequest("sources.transit_off");
            try
            {
                return Results.Ok(await entur.SearchAsync(q ?? "", client, ct));
            }
            catch (SourceException e)
            {
                return ApiError.Status(StatusCodes.Status502BadGateway, e.Code);
            }
        }).RequireAuthorization().RequireRateLimiting(RateLimits.Search);

        app.MapGet("/api/addresses", async (string? q, AddressSearch addresses, IDispatcher d, CancellationToken ct) =>
        {
            // Only useful for Min Renovasjon; without a key there is nothing to add the address to.
            if (!(await d.Query<GetSourceSettings, SourceSettingsView>(new GetSourceSettings(), ct)).WasteKeySet)
                return ApiError.BadRequest("sources.waste_off");
            try
            {
                return Results.Ok(await addresses.SearchAsync(q ?? "", ct));
            }
            catch (SourceException e)
            {
                return ApiError.Status(StatusCodes.Status502BadGateway, e.Code);
            }
        }).RequireAuthorization().RequireRateLimiting(RateLimits.Search);

        app.MapGet("/api/places", async (string? q, PlaceSearch places, CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await places.SearchAsync(q ?? "", ct));
            }
            catch (SourceException e)
            {
                return ApiError.Status(StatusCodes.Status502BadGateway, e.Code);
            }
        }).RequireAuthorization().RequireRateLimiting(RateLimits.Search);
    }
}
