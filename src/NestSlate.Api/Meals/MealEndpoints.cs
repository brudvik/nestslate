using System.Security.Claims;
using NestSlate.Api.Auth;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Meals;

namespace NestSlate.Api.Meals;

/// <summary>A day's dinner.</summary>
/// <param name="Text">The dinner, or empty to clear the day.</param>
public sealed record SetMealRequest(string? Text);

/// <summary>The family's dinner plan: members read and write it under <c>/api/families/{familyId}/meals</c>.</summary>
public static class MealEndpoints
{
    /// <summary>Maps the endpoints.</summary>
    /// <param name="app">The route builder.</param>
    public static void MapMealEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/families/{familyId:guid}/meals").RequireAuthorization();
        group.MapGet("/", (Guid familyId, DateOnly from, DateOnly to, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
            d.Query<ListMeals, IReadOnlyList<MealView>>(new ListMeals(familyId, from, to, user.UserId()), ct));
        group.MapPut("/{date}", async (Guid familyId, DateOnly date, SetMealRequest r, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new SetMeal(familyId, date, r.Text, user.UserId()), ct);
            return Results.NoContent();
        });
    }
}
