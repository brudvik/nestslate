using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Domain.Dashboards;
using NestSlate.Domain.Devices;

namespace NestSlate.Application.Display;

/// <summary>What displays may reach beyond their board: found by token, limited to the widgets they show.</summary>
internal static class DisplayDevice
{
    /// <summary>The active display a token belongs to.</summary>
    /// <param name="db">The database.</param>
    /// <param name="token">The bearer token.</param>
    /// <param name="ct">Cancellation.</param>
    /// <returns>The display.</returns>
    /// <exception cref="AccessDeniedException">The token is not an active display's.</exception>
    public static async Task<Device> ByTokenAsync(INestSlateDb db, string? token, CancellationToken ct)
    {
        if (!SecretToken.IsWellFormed(token)) throw new AccessDeniedException();
        var hash = SecretToken.Hash(token!);
        return await db.Devices.AsNoTracking().SingleOrDefaultAsync(d => (d.TokenHash == hash || d.PendingTokenHash == hash) && d.RevokedAtUtc == null, ct)
            ?? throw new AccessDeniedException();
    }

    /// <summary>
    /// Every widget the display may show: on its main board and the boards in its rotation, in every layout, without
    /// private widgets when it stands in a shared space.
    /// </summary>
    /// <param name="db">The database.</param>
    /// <param name="device">The display.</param>
    /// <param name="ct">Cancellation.</param>
    /// <returns>The widgets.</returns>
    public static async Task<IReadOnlyList<WidgetPlacement>> VisibleWidgetsAsync(INestSlateDb db, Device device, CancellationToken ct)
    {
        var boardIds = device.Rotation.Prepend(device.DashboardId ?? Guid.Empty).ToList();
        var boards = await db.Dashboards.AsNoTracking().Where(b => b.FamilyId == device.FamilyId && boardIds.Contains(b.Id)).ToListAsync(ct);
        return boards.SelectMany(b =>
        {
            var (widgets, layouts) = WidgetPrivacy.Visible(b, device.SharedSpace);
            return widgets.Concat(layouts.SelectMany(l => l.Widgets));
        }).ToList();
    }
}
