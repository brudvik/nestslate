using NestSlate.Application.Abstractions;

namespace NestSlate.Application.Platform;

/// <summary>Where NestSlate's updates stand. Site administrators only (the endpoint checks).</summary>
/// <param name="Running">The release this server runs.</param>
public sealed record GetUpdateStatus(string Running) : IQuery<UpdateView>;

/// <summary>Handles <see cref="GetUpdateStatus"/>.</summary>
/// <param name="channel">The hand-over to the updater.</param>
internal sealed class GetUpdateStatusHandler(IUpdateChannel channel) : IQueryHandler<GetUpdateStatus, UpdateView>
{
    /// <inheritdoc />
    public Task<UpdateView> Handle(GetUpdateStatus query, CancellationToken ct) => Task.FromResult(channel.Status(query.Running));
}
