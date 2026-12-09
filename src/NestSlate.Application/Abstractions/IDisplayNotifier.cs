namespace NestSlate.Application.Abstractions;

/// <summary>
/// Tells displays what happened to them, in real time (SignalR in the API). Called after the change is saved, so a
/// display that reacts by asking the server always sees the new state.
/// </summary>
public interface IDisplayNotifier
{
    /// <summary>The pairing request was approved: the waiting display may now show its board.</summary>
    /// <param name="sessionId">The pairing session.</param>
    /// <param name="ct">Cancels the send.</param>
    Task PairedAsync(Guid sessionId, CancellationToken ct);

    /// <summary>What these displays show changed (new layout, other board, board deleted): they fetch their board again.</summary>
    /// <param name="deviceIds">The displays affected.</param>
    /// <param name="ct">Cancels the send.</param>
    Task BoardChangedAsync(IReadOnlyCollection<Guid> deviceIds, CancellationToken ct);

    /// <summary>The device was revoked: the display must forget its token, and its connections are closed.</summary>
    /// <param name="deviceId">The device.</param>
    /// <param name="ct">Cancels the send.</param>
    Task RevokedAsync(Guid deviceId, CancellationToken ct);
}
