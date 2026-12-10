using System.Security.Claims;
using NestSlate.Api.Auth;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Messages;

namespace NestSlate.Api.Messages;

/// <summary>Posts a message to the family's screens.</summary>
/// <param name="Text">The message.</param>
/// <param name="ExpiresAtUtc">When it no longer holds, or <c>null</c> to keep it until removed.</param>
public sealed record PostMessageRequest(string Text, DateTime? ExpiresAtUtc = null);

/// <summary>The family's messages: members list and post; the author or an administrator removes one.</summary>
public static class MessageEndpoints
{
    /// <summary>Maps <c>/api/families/{familyId}/messages</c>.</summary>
    /// <param name="app">The route builder.</param>
    public static void MapMessageEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/families/{familyId:guid}/messages").RequireAuthorization();
        group.MapGet("/", (Guid familyId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
            d.Query<ListFamilyMessages, IReadOnlyList<FamilyMessageView>>(new ListFamilyMessages(familyId, user.UserId()), ct));
        group.MapPost("/", async (Guid familyId, PostMessageRequest r, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            var id = Guid.CreateVersion7();
            await d.Send(new PostFamilyMessage(id, familyId, r.Text, r.ExpiresAtUtc, user.UserId()), ct);
            return Results.Ok(new { id });
        });
        group.MapDelete("/{messageId:guid}", async (Guid familyId, Guid messageId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new DeleteFamilyMessage(familyId, messageId, user.UserId()), ct);
            return Results.NoContent();
        });
    }
}
