using NestSlate.Application.Abstractions;

namespace NestSlate.Workers;

/// <summary>
/// The workers' stand-in for <see cref="IDisplayNotifier"/>. Only the API holds the display connections, and the workers
/// never run the commands that notify screens, but the application layer registers every handler, and the host
/// validates them all at start in Development. Without this the workers would not start there.
/// </summary>
internal sealed class NoDisplayNotifier : IDisplayNotifier
{
    /// <inheritdoc />
    public Task PairedAsync(Guid sessionId, CancellationToken ct) => Task.CompletedTask;

    /// <inheritdoc />
    public Task BoardChangedAsync(IReadOnlyCollection<Guid> deviceIds, CancellationToken ct) => Task.CompletedTask;

    /// <inheritdoc />
    public Task RevokedAsync(Guid deviceId, CancellationToken ct) => Task.CompletedTask;
}
