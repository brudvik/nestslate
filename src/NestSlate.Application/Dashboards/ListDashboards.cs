using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;

namespace NestSlate.Application.Dashboards;

/// <summary>The family's boards, for any member.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="ActorId">Who is asking.</param>
public sealed record ListDashboards(Guid FamilyId, Guid ActorId) : IQuery<IReadOnlyList<DashboardSummary>>;

/// <summary>Handles <see cref="ListDashboards"/>.</summary>
/// <param name="db">The write model.</param>
internal sealed class ListDashboardsHandler(INestSlateDb db) : IQueryHandler<ListDashboards, IReadOnlyList<DashboardSummary>>
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<DashboardSummary>> Handle(ListDashboards query, CancellationToken ct)
    {
        await db.ForMemberAsync(query.FamilyId, query.ActorId, ct);
        var boards = await db.Dashboards.AsNoTracking().Where(d => d.FamilyId == query.FamilyId).OrderBy(d => d.Name).ToListAsync(ct);
        var showing = await db.Devices.AsNoTracking()
            .Where(d => d.FamilyId == query.FamilyId && d.RevokedAtUtc == null && d.DashboardId != null)
            .Select(d => d.DashboardId!.Value).ToListAsync(ct);
        return boards.Select(b => new DashboardSummary(b.Id, b.Name, b.Widgets.Count, showing.Count(id => id == b.Id), b.UpdatedAtUtc)).ToList();
    }
}
