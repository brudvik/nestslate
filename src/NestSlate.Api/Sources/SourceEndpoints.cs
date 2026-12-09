using System.Security.Claims;
using NestSlate.Api.Auth;
using NestSlate.Api.Hosting;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Sources;
using NestSlate.Domain.Sources;
using NestSlate.Sources;

namespace NestSlate.Api.Sources;

/// <summary>Adds an ICS source to a family.</summary>
/// <param name="Kind">Calendar or waste.</param>
/// <param name="Name">Name shown in Studio.</param>
/// <param name="Url">The ICS link; stored encrypted and never shown again.</param>
public sealed record AddSourceRequest(SourceKind Kind, string Name, string Url);

/// <summary>Whether weather is available on this installation, for Studio.</summary>
/// <param name="WeatherEnabled">The site administrator has set the MET contact.</param>
public sealed record SourceStatusView(bool WeatherEnabled);

/// <summary>
/// A family's sources (members list, administrators add and delete; the link is never returned) and the place search
/// for the weather widget, proxied so browsers do not call Kartverket themselves.
/// </summary>
public static class SourceEndpoints
{
    /// <summary>Maps <c>/api/families/{familyId}/sources</c> and <c>/api/places</c>.</summary>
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
        group.MapDelete("/{sourceId:guid}", async (Guid familyId, Guid sourceId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new DeleteFamilySource(familyId, sourceId, user.UserId()), ct);
            return Results.NoContent();
        });

        app.MapGet("/api/sources/status", async (IDispatcher d, CancellationToken ct) =>
            new SourceStatusView((await d.Query<NestSlate.Application.Platform.GetSourceSettings, NestSlate.Application.Platform.SourceSettingsView>(
                new NestSlate.Application.Platform.GetSourceSettings(), ct)).MetContact is not null)).RequireAuthorization();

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
