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
/// <param name="Rotation">Boards that take turns with this one, in order; their widgets' data is in <paramref name="Data"/>.</param>
/// <param name="RotationSeconds">How long each board stays on screen.</param>
/// <param name="CanControl">Whether people at the display may switch things in the smart home from it.</param>
public sealed record DisplayBoard(Guid Id, string Name, DateTime UpdatedAtUtc, IReadOnlyList<WidgetView> Widgets,
    IReadOnlyDictionary<Guid, WidgetData> Data, IReadOnlyList<LayoutView> Layouts, IReadOnlyList<RotationBoard> Rotation, int RotationSeconds, bool CanControl);

/// <summary>A board that takes turns with the display's main board.</summary>
/// <param name="Id">The board.</param>
/// <param name="Name">Its name.</param>
/// <param name="Widgets">Its widgets.</param>
/// <param name="Layouts">Its layouts for parts of the day.</param>
public sealed record RotationBoard(Guid Id, string Name, IReadOnlyList<WidgetView> Widgets, IReadOnlyList<LayoutView> Layouts);

/// <summary>A paired display asks for its board with its device token.</summary>
/// <param name="Token">The device token.</param>
public sealed record GetDisplayBoard(string? Token) : IQuery<DisplayBoard?>;

/// <summary>Handles <see cref="GetDisplayBoard"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="people">Members' names, for the family's own widgets.</param>
/// <param name="smartHome">Reads smart-home widgets.</param>
/// <param name="clock">The current time.</param>
internal sealed class GetDisplayBoardHandler(INestSlateDb db, IPeopleDirectory people, SmartHome.SmartHomeServices smartHome, IClock clock) : IQueryHandler<GetDisplayBoard, DisplayBoard?>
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
        var rotation = new List<Domain.Dashboards.Dashboard>();
        foreach (var id in device.Rotation)
        {
            if (await db.Dashboards.AsNoTracking().SingleOrDefaultAsync(b => b.Id == id && b.FamilyId == device.FamilyId, ct) is { } other)
                rotation.Add(other);
        }
        // A display in a shared space never gets private widgets, nor their data.
        var main = WidgetPrivacy.Visible(board, device.SharedSpace);
        var others = rotation.Select(b => (Board: b, Shown: WidgetPrivacy.Visible(b, device.SharedSpace))).ToList();
        // Data for every layout of every board, so the display switches on time without asking.
        var all = new[] { main }.Concat(others.Select(o => o.Shown)).SelectMany(s => s.Widgets.Concat(s.Layouts.SelectMany(l => l.Widgets))).ToList();
        var data = await WidgetDataReader.ReadAsync(db, people, smartHome, device.FamilyId, all, clock.UtcNow, ct);
        var views = WidgetPrivacy.Views(main);
        return new DisplayBoard(board.Id, board.Name, board.UpdatedAtUtc, views.Widgets, data, views.Layouts,
            others.Select(o =>
            {
                var v = WidgetPrivacy.Views(o.Shown);
                return new RotationBoard(o.Board.Id, o.Board.Name, v.Widgets, v.Layouts);
            }).ToList(),
            device.RotationSeconds, device.AllowControl);
    }
}
