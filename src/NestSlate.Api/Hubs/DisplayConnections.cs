using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;

namespace NestSlate.Api.Hubs;

/// <summary>
/// The open hub connections of each paired display, so revoking a device can close them at once instead of waiting
/// for the display to cooperate. In-memory: one API instance; with several instances (Redis backplane) each closes
/// its own, because the revoke message reaches all of them.
/// </summary>
public sealed class DisplayConnections
{
    private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<string, HubCallerContext>> _byDevice = new();

    /// <summary>Remembers a connection of a paired display.</summary>
    /// <param name="deviceId">The device.</param>
    /// <param name="context">The connection.</param>
    public void Add(Guid deviceId, HubCallerContext context) =>
        _byDevice.GetOrAdd(deviceId, _ => new())[context.ConnectionId] = context;

    /// <summary>Forgets a connection that closed.</summary>
    /// <param name="deviceId">The device.</param>
    /// <param name="connectionId">The connection.</param>
    public void Remove(Guid deviceId, string connectionId)
    {
        if (_byDevice.TryGetValue(deviceId, out var connections)) connections.TryRemove(connectionId, out _);
    }

    /// <summary>Closes every connection of a device.</summary>
    /// <param name="deviceId">The revoked device.</param>
    public void AbortAll(Guid deviceId)
    {
        if (!_byDevice.TryRemove(deviceId, out var connections)) return;
        foreach (var context in connections.Values) context.Abort();
    }
}
