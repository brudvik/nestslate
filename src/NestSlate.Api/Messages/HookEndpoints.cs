using System.Security.Claims;
using System.Text;
using System.Text.Json;
using NestSlate.Api.Auth;
using NestSlate.Api.Hosting;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Messages;

namespace NestSlate.Api.Messages;

/// <summary>A webhook to make.</summary>
/// <param name="Name">Shown as the author of its messages, such as «Homey».</param>
public sealed record CreateHookRequest(string Name);

/// <summary>A message from a webhook, as JSON.</summary>
/// <param name="Text">The message.</param>
/// <param name="Minutes">How long it shows; an hour unless given.</param>
public sealed record HookMessageRequest(string? Text, int? Minutes);

/// <summary>
/// Webhooks that post messages. Administrators make and remove them under <c>/api/families/{familyId}/hooks</c>; the
/// token is in the answer once. Anything can then post to <c>POST /api/hooks/messages</c> with
/// <c>Authorization: Bearer {token}</c>, or to <c>POST /api/hooks/messages/{token}</c> for tools that cannot set
/// headers (such as some Homey flow cards). The body is JSON (<c>{"text": "…", "minutes": 30}</c>) or plain text,
/// then with <c>?minutes=</c>. Answers say nothing about why a token is refused.
/// </summary>
public static class HookEndpoints
{
    private const int MaxBodyBytes = 4096;

    /// <summary>Maps the endpoints.</summary>
    /// <param name="app">The endpoint builder.</param>
    public static void MapHookEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/families/{familyId:guid}/hooks").RequireAuthorization();
        group.MapGet("/", (Guid familyId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
            d.Query<ListMessageHooks, IReadOnlyList<MessageHookView>>(new ListMessageHooks(familyId, user.UserId()), ct));
        group.MapPost("/", async (Guid familyId, CreateHookRequest r, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            var (id, token) = (Guid.CreateVersion7(), SecretToken.New());
            await d.Send(new CreateMessageHook(id, familyId, r.Name ?? "", token, user.UserId()), ct);
            return Results.Ok(new { id, token });
        });
        group.MapDelete("/{hookId:guid}", async (Guid familyId, Guid hookId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new DeleteMessageHook(familyId, hookId, user.UserId()), ct);
            return Results.NoContent();
        });

        app.MapPost("/api/hooks/messages", (HttpRequest request, IDispatcher d, CancellationToken ct) =>
            PostAsync(Display.DisplayEndpoints.BearerToken(request), request, d, ct)).RequireRateLimiting(RateLimits.Hooks);
        app.MapPost("/api/hooks/messages/{token}", (string token, HttpRequest request, IDispatcher d, CancellationToken ct) =>
            PostAsync(token, request, d, ct)).RequireRateLimiting(RateLimits.Hooks);
    }

    private static async Task<IResult> PostAsync(string? token, HttpRequest request, IDispatcher d, CancellationToken ct)
    {
        var (text, minutes) = await ReadAsync(request, ct);
        if (text is null) return Results.BadRequest(new { code = "message.text_required" });
        try
        {
            await d.Send(new PostHookMessage(token, text, minutes), ct);
            return Results.NoContent();
        }
        catch (AccessDeniedException)
        {
            return Results.Unauthorized();
        }
    }

    private static async Task<(string? Text, int? Minutes)> ReadAsync(HttpRequest request, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[1024];
        int read;
        while ((read = await request.Body.ReadAsync(chunk, ct)) > 0)
        {
            if (buffer.Length + read > MaxBodyBytes) return (null, null);
            buffer.Write(chunk, 0, read);
        }
        var body = Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
        int? queryMinutes = int.TryParse(request.Query["minutes"], out var m) ? m : null;
        if (request.ContentType?.StartsWith("application/json", StringComparison.OrdinalIgnoreCase) == true)
        {
            try
            {
                var json = JsonSerializer.Deserialize<HookMessageRequest>(body, JsonSerializerOptions.Web);
                return (json?.Text, json?.Minutes ?? queryMinutes);
            }
            catch (JsonException)
            {
                return (null, null);
            }
        }
        return (string.IsNullOrWhiteSpace(body) ? request.Query["text"].FirstOrDefault() : body, queryMinutes);
    }
}
