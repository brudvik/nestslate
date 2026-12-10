using NestSlate.Application.Abstractions;
using NestSlate.Domain.Common;

namespace NestSlate.Application.Platform;

/// <summary>
/// Asks the updater to check for a new release, or to install one. Site administrators only (the endpoint checks). The
/// updater runs it within a minute; the version only guards against installing something else than what was shown.
/// </summary>
/// <param name="Install"><c>true</c> to install <paramref name="Version"/>, <c>false</c> to check GitHub now.</param>
/// <param name="Version">The release to install.</param>
/// <param name="Running">The release this server runs.</param>
/// <param name="ActorId">The site administrator.</param>
public sealed record RequestUpdate(bool Install, string? Version, string Running, Guid ActorId) : ICommand;

/// <summary>Handles <see cref="RequestUpdate"/>.</summary>
/// <param name="channel">The hand-over to the updater.</param>
internal sealed class RequestUpdateHandler(IUpdateChannel channel) : ICommandHandler<RequestUpdate>
{
    /// <inheritdoc />
    /// <exception cref="DomainException"><c>update.no_updater</c>, <c>update.busy</c> or <c>update.not_available</c>.</exception>
    public Task Handle(RequestUpdate command, CancellationToken ct)
    {
        var status = channel.Status(command.Running);
        if (!status.UpdaterRunning) throw new DomainException("update.no_updater");
        if (status.Phase is "Downloading" or "Verifying" or "BackingUp" or "Installing" or "Starting") throw new DomainException("update.busy");
        if (!command.Install)
        {
            channel.RequestCheck(command.ActorId);
            return Task.CompletedTask;
        }
        if (!status.Available || status.Latest != command.Version) throw new DomainException("update.not_available");
        channel.RequestInstall(command.Version!, command.ActorId);
        return Task.CompletedTask;
    }
}
