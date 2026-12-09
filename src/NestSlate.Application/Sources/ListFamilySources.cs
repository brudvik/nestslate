using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;
using NestSlate.Domain.Sources;

namespace NestSlate.Application.Sources;

/// <summary>A family's source as browsers see it: never the link itself.</summary>
/// <param name="Id">The source.</param>
/// <param name="Kind">Calendar or waste.</param>
/// <param name="Name">Its name.</param>
/// <param name="Host">The link's host.</param>
/// <param name="FetchedAtUtc">Last successful fetch, or <c>null</c>.</param>
/// <param name="Error">Error code of the last attempt, or <c>null</c>.</param>
public sealed record FamilySourceView(Guid Id, SourceKind Kind, string Name, string Host, DateTime? FetchedAtUtc, string? Error);

/// <summary>A family's sources, for any member (Studio needs them to choose from).</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="ActorId">Who is asking.</param>
public sealed record ListFamilySources(Guid FamilyId, Guid ActorId) : IQuery<IReadOnlyList<FamilySourceView>>;

/// <summary>Handles <see cref="ListFamilySources"/>.</summary>
/// <param name="db">The write model.</param>
internal sealed class ListFamilySourcesHandler(INestSlateDb db) : IQueryHandler<ListFamilySources, IReadOnlyList<FamilySourceView>>
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<FamilySourceView>> Handle(ListFamilySources query, CancellationToken ct)
    {
        await db.ForMemberAsync(query.FamilyId, query.ActorId, ct);
        var sources = await db.FamilySources.AsNoTracking().Where(s => s.FamilyId == query.FamilyId).OrderBy(s => s.Name).ToListAsync(ct);
        var keys = sources.Select(s => s.SnapshotKey).ToList();
        var snapshots = await db.SourceSnapshots.AsNoTracking().Where(s => keys.Contains(s.Key)).ToDictionaryAsync(s => s.Key, ct);
        return sources.Select(s =>
        {
            var snap = snapshots.GetValueOrDefault(s.SnapshotKey);
            return new FamilySourceView(s.Id, s.Kind, s.Name, s.Host, snap?.FetchedAtUtc, snap?.Error);
        }).ToList();
    }
}
