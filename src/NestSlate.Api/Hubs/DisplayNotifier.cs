using Microsoft.AspNetCore.SignalR;
using NestSlate.Application.Abstractions;

namespace NestSlate.Api.Hubs;

/// <summary>Sends <c>paired</c>, <c>board</c> and <c>revoked</c> to displays through <see cref="DisplayHub"/>.</summary>
/// <param name="hub">The hub's clients.</param>
/// <param name="connections">Open connections of paired displays.</param>
public sealed class DisplayNotifier(IHubContext<DisplayHub> hub, DisplayConnections connections) : IDisplayNotifier
{
    /// <inheritdoc />
    public Task PairedAsync(Guid sessionId, CancellationToken ct) =>
        hub.Clients.Group(DisplayHub.PairingGroup(sessionId)).SendAsync("paired", ct);

    /// <inheritdoc />
    public Task BoardChangedAsync(IReadOnlyCollection<Guid> deviceIds, CancellationToken ct) => deviceIds.Count == 0
        ? Task.CompletedTask
        : hub.Clients.Groups(deviceIds.Select(DisplayHub.DeviceGroup).ToList()).SendAsync("board", ct);

    /// <inheritdoc />
    public async Task RevokedAsync(Guid deviceId, CancellationToken ct)
    {
        // Tell the display first so it locks and starts over, then close the connection for a display that does not.
        await hub.Clients.Group(DisplayHub.DeviceGroup(deviceId)).SendAsync("revoked", ct);
        connections.AbortAll(deviceId);
    }
}
