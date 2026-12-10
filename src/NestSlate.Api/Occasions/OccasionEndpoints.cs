using System.Security.Claims;
using NestSlate.Api.Auth;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Occasions;
using NestSlate.Domain.Occasions;

namespace NestSlate.Api.Occasions;

/// <summary>Adds a birthday or a countdown.</summary>
/// <param name="Kind">Birthday or countdown.</param>
/// <param name="Name">Whose birthday, or what is coming.</param>
/// <param name="Month">Month, 1–12.</param>
/// <param name="Day">Day of the month.</param>
/// <param name="Year">Birth year (optional) or the countdown's year.</param>
public sealed record AddOccasionRequest(OccasionKind Kind, string Name, int Month, int Day, int? Year);

/// <summary>The family's birthdays and countdowns: members list them, administrators add and remove.</summary>
public static class OccasionEndpoints
{
    /// <summary>Maps <c>/api/families/{familyId}/occasions</c>.</summary>
    /// <param name="app">The route builder.</param>
    public static void MapOccasionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/families/{familyId:guid}/occasions").RequireAuthorization();
        group.MapGet("/", (Guid familyId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
            d.Query<ListOccasions, IReadOnlyList<OccasionView>>(new ListOccasions(familyId, user.UserId()), ct));
        group.MapPost("/", async (Guid familyId, AddOccasionRequest r, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            var id = Guid.CreateVersion7();
            await d.Send(new AddOccasion(id, familyId, r.Kind, r.Name, r.Month, r.Day, r.Year, user.UserId()), ct);
            return Results.Ok(new { id });
        });
        group.MapDelete("/{occasionId:guid}", async (Guid familyId, Guid occasionId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new DeleteOccasion(familyId, occasionId, user.UserId()), ct);
            return Results.NoContent();
        });
    }
}
