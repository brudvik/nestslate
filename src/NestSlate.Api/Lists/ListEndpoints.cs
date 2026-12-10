using System.Security.Claims;
using NestSlate.Api.Auth;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Lists;
using NestSlate.Domain.Lists;

namespace NestSlate.Api.Lists;

/// <summary>Creates a list.</summary>
/// <param name="Kind">Shopping or tasks.</param>
/// <param name="Name">Its name.</param>
public sealed record CreateListRequest(ListKind Kind, string Name);

/// <summary>Adds an item to a list.</summary>
/// <param name="Text">What to buy or do.</param>
/// <param name="AssigneeId">Whose task it is (task lists only), or <c>null</c>.</param>
public sealed record AddItemRequest(string Text, Guid? AssigneeId = null);

/// <summary>Ticks an item off, or back on.</summary>
/// <param name="Done">Bought or done.</param>
public sealed record SetDoneRequest(bool Done);

/// <summary>
/// The family's lists: members list them and add, tick off and remove items; administrators create and delete lists.
/// Screens never change a list: these endpoints are for signed-in members only.
/// </summary>
public static class ListEndpoints
{
    /// <summary>Maps <c>/api/families/{familyId}/lists</c>.</summary>
    /// <param name="app">The route builder.</param>
    public static void MapListEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/families/{familyId:guid}/lists").RequireAuthorization();
        group.MapGet("/", (Guid familyId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
            d.Query<ListFamilyLists, IReadOnlyList<FamilyListView>>(new ListFamilyLists(familyId, user.UserId()), ct));
        group.MapPost("/", async (Guid familyId, CreateListRequest r, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            var id = Guid.CreateVersion7();
            await d.Send(new CreateFamilyList(id, familyId, r.Kind, r.Name, user.UserId()), ct);
            return Results.Ok(new { id });
        });
        group.MapDelete("/{listId:guid}", async (Guid familyId, Guid listId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new DeleteFamilyList(familyId, listId, user.UserId()), ct);
            return Results.NoContent();
        });
        group.MapPost("/{listId:guid}/items", async (Guid familyId, Guid listId, AddItemRequest r, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            var id = Guid.CreateVersion7();
            await d.Send(new AddListItem(id, familyId, listId, r.Text, r.AssigneeId, user.UserId()), ct);
            return Results.Ok(new { id });
        });
        group.MapPut("/{listId:guid}/items/{itemId:guid}/done", async (Guid familyId, Guid listId, Guid itemId, SetDoneRequest r, ClaimsPrincipal user,
            IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new SetListItemDone(familyId, listId, itemId, r.Done, user.UserId()), ct);
            return Results.NoContent();
        });
        group.MapDelete("/{listId:guid}/items/{itemId:guid}", async (Guid familyId, Guid listId, Guid itemId, ClaimsPrincipal user, IDispatcher d,
            CancellationToken ct) =>
        {
            await d.Send(new RemoveListItem(familyId, listId, itemId, user.UserId()), ct);
            return Results.NoContent();
        });
        group.MapPost("/{listId:guid}/clear-done", async (Guid familyId, Guid listId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new ClearDoneListItems(familyId, listId, user.UserId()), ct);
            return Results.NoContent();
        });
    }
}
