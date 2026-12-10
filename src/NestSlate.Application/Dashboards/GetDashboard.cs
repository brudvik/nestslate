using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;

namespace NestSlate.Application.Dashboards;

/// <summary>A board with its layout, for any member; administrators may edit it.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="DashboardId">The board.</param>
/// <param name="ActorId">Who is asking.</param>
public sealed record GetDashboard(Guid FamilyId, Guid DashboardId, Guid ActorId) : IQuery<DashboardDetails>;

/// <summary>Handles <see cref="GetDashboard"/>.</summary>
/// <param name="db">The write model.</param>
internal sealed class GetDashboardHandler(INestSlateDb db) : IQueryHandler<GetDashboard, DashboardDetails>
{
    /// <inheritdoc />
    public async Task<DashboardDetails> Handle(GetDashboard query, CancellationToken ct)
    {
        var family = await db.ForMemberAsync(query.FamilyId, query.ActorId, ct);
        var board = await db.DashboardInAsync(query.FamilyId, query.DashboardId, ct);
        return new DashboardDetails(board.Id, board.Name, board.Widgets.Select(WidgetView.From).ToList(), board.UpdatedAtUtc,
            family.IsAdmin(query.ActorId), board.Layouts.Select(LayoutView.From).ToList());
    }
}
