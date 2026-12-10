using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;

namespace NestSlate.Application.Display;

/// <summary>Tells a family's screens that something they may show (messages, lists, occasions) changed.</summary>
internal static class FamilyDisplays
{
    /// <summary>
    /// Every active screen of the family fetches its board again. Screens whose board does not use the changed content
    /// fetch for nothing, which is cheap and keeps this from having to know which boards use what.
    /// </summary>
    /// <param name="displays">Reaches the screens.</param>
    /// <param name="db">The write model.</param>
    /// <param name="familyId">The family.</param>
    /// <param name="ct">Cancels the send.</param>
    /// <returns>A task.</returns>
    public static async Task FamilyContentChangedAsync(this IDisplayNotifier displays, INestSlateDb db, Guid familyId, CancellationToken ct)
    {
        var ids = await db.Devices.AsNoTracking().Where(d => d.FamilyId == familyId && d.RevokedAtUtc == null).Select(d => d.Id).ToListAsync(ct);
        if (ids.Count > 0) await displays.BoardChangedAsync(ids, ct);
    }
}
