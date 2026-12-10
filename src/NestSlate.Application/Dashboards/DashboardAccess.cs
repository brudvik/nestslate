using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Domain.Dashboards;

namespace NestSlate.Application.Dashboards;

/// <summary>Loads a board that belongs to a given family; a board in another family is reported as not found.</summary>
internal static class DashboardAccess
{
    /// <summary>The board, when it belongs to the family.</summary>
    /// <param name="db">The write model.</param>
    /// <param name="familyId">The family (already checked for the actor).</param>
    /// <param name="dashboardId">The board.</param>
    /// <param name="ct">Cancels the read.</param>
    /// <returns>The board.</returns>
    /// <exception cref="NotFoundException"><c>dashboard.not_found</c>.</exception>
    public static async Task<Dashboard> DashboardInAsync(this INestSlateDb db, Guid familyId, Guid dashboardId, CancellationToken ct) =>
        await db.Dashboards.SingleOrDefaultAsync(d => d.Id == dashboardId && d.FamilyId == familyId, ct)
        ?? throw new NotFoundException("dashboard.not_found");

    /// <summary>The active displays showing a board.</summary>
    /// <param name="db">The write model.</param>
    /// <param name="dashboardId">The board.</param>
    /// <param name="ct">Cancels the read.</param>
    /// <returns>Their ids.</returns>
    public static async Task<List<Guid>> DevicesShowingAsync(this INestSlateDb db, Guid dashboardId, CancellationToken ct) =>
        [.. (await db.FamilyDevicesShowingAsync(dashboardId, ct)).Select(d => d.Id)];

    /// <summary>
    /// The family's active displays that show a board, as main board or in their rotation. Rotations are JSON, so the
    /// family's few displays are filtered in memory.
    /// </summary>
    /// <param name="db">The database.</param>
    /// <param name="dashboardId">The board.</param>
    /// <param name="ct">Cancellation.</param>
    /// <returns>The displays, tracked so callers can change them.</returns>
    public static async Task<List<Domain.Devices.Device>> FamilyDevicesShowingAsync(this INestSlateDb db, Guid dashboardId, CancellationToken ct)
    {
        var familyId = await db.Dashboards.Where(b => b.Id == dashboardId).Select(b => (Guid?)b.FamilyId).SingleOrDefaultAsync(ct);
        if (familyId is null) return [];
        var devices = await db.Devices.Where(d => d.FamilyId == familyId && d.RevokedAtUtc == null).ToListAsync(ct);
        return [.. devices.Where(d => d.Shows(dashboardId))];
    }
}
