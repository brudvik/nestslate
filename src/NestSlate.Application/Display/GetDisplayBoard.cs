using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Dashboards;

namespace NestSlate.Application.Display;

/// <summary>Everything a display needs to draw its board in one answer.</summary>
/// <param name="Id">The board.</param>
/// <param name="Name">Its name.</param>
/// <param name="UpdatedAtUtc">When it was last saved.</param>
/// <param name="Widgets">Its widgets.</param>
/// <param name="Data">Data for the widgets that use a source, by widget id, in every layout.</param>
/// <param name="Layouts">Other layouts for parts of the day; the display picks by its own clock.</param>
public sealed record DisplayBoard(Guid Id, string Name, DateTime UpdatedAtUtc, IReadOnlyList<WidgetView> Widgets,
    IReadOnlyDictionary<Guid, WidgetData> Data, IReadOnlyList<LayoutView> Layouts);

/// <summary>A paired display asks for its board with its device token.</summary>
/// <param name="Token">The device token.</param>
public sealed record GetDisplayBoard(string? Token) : IQuery<DisplayBoard?>;

/// <summary>Handles <see cref="GetDisplayBoard"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="people">Members' names, for the family's own widgets.</param>
/// <param name="clock">The current time.</param>
internal sealed class GetDisplayBoardHandler(INestSlateDb db, IPeopleDirectory people, IClock clock) : IQueryHandler<GetDisplayBoard, DisplayBoard?>
{
    /// <inheritdoc />
    /// <exception cref="AccessDeniedException">The token is not an active device.</exception>
    public async Task<DisplayBoard?> Handle(GetDisplayBoard query, CancellationToken ct)
    {
        if (!SecretToken.IsWellFormed(query.Token)) throw new AccessDeniedException();
        var hash = SecretToken.Hash(query.Token!);
        var device = await db.Devices.AsNoTracking().SingleOrDefaultAsync(d => (d.TokenHash == hash || d.PendingTokenHash == hash) && d.RevokedAtUtc == null, ct)
            ?? throw new AccessDeniedException();
        if (device.DashboardId is not { } dashboardId) return null;
        var board = await db.Dashboards.AsNoTracking().SingleOrDefaultAsync(b => b.Id == dashboardId && b.FamilyId == device.FamilyId, ct);
        if (board is null) return null;
        // Data for every layout, so the display switches on time without asking.
        var all = board.Widgets.Concat(board.Layouts.SelectMany(l => l.Widgets)).ToList();
        var data = await WidgetDataReader.ReadAsync(db, people, device.FamilyId, all, clock.UtcNow, ct);
        return new DisplayBoard(board.Id, board.Name, board.UpdatedAtUtc, board.Widgets.Select(WidgetView.From).ToList(), data,
            board.Layouts.Select(LayoutView.From).ToList());
    }
}
