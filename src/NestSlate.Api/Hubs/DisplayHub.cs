using Microsoft.AspNetCore.SignalR;

namespace NestSlate.Api.Hubs;

/// <summary>
/// Real-time channel for NestSlate Display. Groups: pairing:{sessionId} while a QR code is shown,
/// device:{deviceId} once paired. "revoked" is sent to device:{id} before the connection is aborted.
/// </summary>
public sealed class DisplayHub : Hub
{
    // TODO: authenticate devices by token (NestSlate Connect) and join the device group.
}
