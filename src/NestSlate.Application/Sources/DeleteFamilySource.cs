using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;

namespace NestSlate.Application.Sources;

/// <summary>A family administrator removes a source; widgets using it show «no source» until given another.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="SourceId">The source.</param>
/// <param name="ActorId">Who removes it.</param>
public sealed record DeleteFamilySource(Guid FamilyId, Guid SourceId, Guid ActorId) : ICommand;

/// <summary>Handles <see cref="DeleteFamilySource"/>.</summary>
/// <param name="db">The write model.</param>
internal sealed class DeleteFamilySourceHandler(INestSlateDb db) : ICommandHandler<DeleteFamilySource>
{
    /// <inheritdoc />
    public async Task Handle(DeleteFamilySource command, CancellationToken ct)
    {
        await db.ForAdminAsync(command.FamilyId, command.ActorId, ct);
        var source = await db.FamilySources.SingleOrDefaultAsync(s => s.Id == command.SourceId && s.FamilyId == command.FamilyId, ct)
            ?? throw new NotFoundException("source.not_found");
        var key = source.SnapshotKey;
        db.FamilySources.Remove(source);
        await db.SourceSnapshots.Where(s => s.Key == key).ExecuteDeleteAsync(ct);
        await db.SaveChangesAsync(ct);
    }
}
