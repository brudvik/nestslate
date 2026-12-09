using Microsoft.AspNetCore.SignalR;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Display;

namespace NestSlate.Api.Hubs;

/// <summary>
/// Real-time channel for NestSlate Display. The display connects with its device token: <c>access_token</c> in the
/// query on WebSockets, a bearer header on the other transports. While pairing it joins <c>pairing:{sessionId}</c> and hears
/// <c>paired</c>; once paired it joins <c>device:{deviceId}</c> and hears <c>revoked</c> (and board updates later).
/// Any other token is disconnected at once. The hub has no methods a display can call.
/// </summary>
/// <param name="dispatcher">Resolves the token.</param>
/// <param name="connections">Tracks paired connections so revoking can close them.</param>
public sealed class DisplayHub(IDispatcher dispatcher, DisplayConnections connections) : Hub
{
    private const string DeviceKey = "deviceId";

    /// <summary>The group a pairing display listens in.</summary>
    /// <param name="sessionId">The pairing session.</param>
    /// <returns>The group name.</returns>
    public static string PairingGroup(Guid sessionId) => $"pairing:{sessionId}";

    /// <summary>The group a paired display listens in.</summary>
    /// <param name="deviceId">The device.</param>
    /// <returns>The group name.</returns>
    public static string DeviceGroup(Guid deviceId) => $"device:{deviceId}";

    /// <summary>Checks the token and joins the display's group, or disconnects.</summary>
    /// <returns>A task.</returns>
    public override async Task OnConnectedAsync()
    {
        // WebSockets carry the token in the query (browsers cannot set headers there); long polling and server-sent
        // events send it as a bearer header.
        var request = Context.GetHttpContext()?.Request;
        var token = request is null ? null : Display.DisplayEndpoints.BearerToken(request) ?? request.Query["access_token"].ToString();
        var status = await dispatcher.Query<GetDisplayStatus, DisplayStatus>(new GetDisplayStatus(token), Context.ConnectionAborted);
        switch (status)
        {
            case { State: DisplayState.Paired, DeviceId: { } deviceId }:
                Context.Items[DeviceKey] = deviceId;
                connections.Add(deviceId, Context);
                await Groups.AddToGroupAsync(Context.ConnectionId, DeviceGroup(deviceId));
                await dispatcher.Send(new TouchDevice(deviceId));
                break;
            case { State: DisplayState.Pairing, SessionId: { } sessionId }:
                await Groups.AddToGroupAsync(Context.ConnectionId, PairingGroup(sessionId));
                break;
            default:
                Context.Abort();
                return;
        }
        await base.OnConnectedAsync();
    }

    /// <summary>Forgets a closed connection.</summary>
    /// <param name="exception">Why it closed, if it failed.</param>
    /// <returns>A task.</returns>
    public override Task OnDisconnectedAsync(Exception? exception)
    {
        if (Context.Items.TryGetValue(DeviceKey, out var id) && id is Guid deviceId) connections.Remove(deviceId, Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
    }
}
