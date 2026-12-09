using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Domain.Sources;

namespace NestSlate.Application.Sources;

/// <summary>Stores the outcome of a fetch: new data, or an error that keeps the last good data.</summary>
/// <param name="Key">The snapshot key.</param>
/// <param name="Data">The data as JSON, or <c>null</c> when the fetch failed.</param>
/// <param name="Error">The error code when it failed.</param>
/// <param name="NextFetchAtUtc">When to fetch again.</param>
public sealed record RecordSourceResult(string Key, string? Data, string? Error, DateTime NextFetchAtUtc) : ICommand;

/// <summary>Handles <see cref="RecordSourceResult"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="clock">The current time.</param>
internal sealed class RecordSourceResultHandler(INestSlateDb db, IClock clock) : ICommandHandler<RecordSourceResult>
{
    /// <inheritdoc />
    public async Task Handle(RecordSourceResult command, CancellationToken ct)
    {
        var snapshot = await db.SourceSnapshots.SingleOrDefaultAsync(s => s.Key == command.Key, ct);
        if (snapshot is null)
        {
            snapshot = new SourceSnapshot(command.Key);
            db.SourceSnapshots.Add(snapshot);
        }
        if (command.Data is not null) snapshot.Store(command.Data, clock.UtcNow, command.NextFetchAtUtc);
        else snapshot.Fail(command.Error ?? "source.failed", command.NextFetchAtUtc);
        await db.SaveChangesAsync(ct);
    }
}
