using NestSlate.Application.Abstractions;
using NestSlate.Application.Display;

namespace NestSlate.Api.Display;

/// <summary>
/// Endpoints a display calls with its device token as <c>Authorization: Bearer …</c>. No cookies: a display has no
/// account, and every call re-checks the token, so a revoked display is refused even if it missed the message.
/// </summary>
public static class DisplayEndpoints
{
    /// <summary>Maps <c>/api/display</c>.</summary>
    /// <param name="app">The route builder.</param>
    public static void MapDisplayEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/display/status", async (HttpRequest request, IDispatcher d, CancellationToken ct) =>
        {
            var status = await d.Query<GetDisplayStatus, DisplayStatus>(new GetDisplayStatus(BearerToken(request)), ct);
            if (status is { State: DisplayState.Paired, DeviceId: { } id }) await d.Send(new TouchDevice(id), ct);
            return status;
        });
        // The board to draw; 204 when the display has none yet, 401 for a token that is not an active device.
        app.MapGet("/api/display/board", async (HttpRequest request, IDispatcher d, CancellationToken ct) =>
        {
            try
            {
                var board = await d.Query<GetDisplayBoard, DisplayBoard?>(new GetDisplayBoard(BearerToken(request)), ct);
                return board is null ? Results.NoContent() : Results.Ok(board);
            }
            catch (AccessDeniedException)
            {
                return Results.Unauthorized();
            }
        });
    }

    /// <summary>The token from <c>Authorization: Bearer …</c>, or <c>null</c>.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The token.</returns>
    public static string? BearerToken(HttpRequest request)
    {
        var header = request.Headers.Authorization.ToString();
        return header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? header["Bearer ".Length..].Trim() : null;
    }
}
