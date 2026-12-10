using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Domain.Dashboards;

namespace NestSlate.Application.Display;

/// <summary>
/// A photo's file for a display. It is given only when the photo is the display's family's and one of the boards the
/// display shows has a photo widget the display may show (so a display in a shared space gets no photos from a
/// private photo widget).
/// </summary>
/// <param name="Token">The display's token.</param>
/// <param name="PhotoId">The photo.</param>
public sealed record GetDisplayPhoto(string? Token, Guid PhotoId) : IQuery<Stream>;

internal sealed class GetDisplayPhotoHandler(INestSlateDb db, IPhotoStore store) : IQueryHandler<GetDisplayPhoto, Stream>
{
    public async Task<Stream> Handle(GetDisplayPhoto query, CancellationToken ct)
    {
        if (!SecretToken.IsWellFormed(query.Token)) throw new AccessDeniedException();
        var hash = SecretToken.Hash(query.Token!);
        var device = await db.Devices.AsNoTracking().SingleOrDefaultAsync(d => (d.TokenHash == hash || d.PendingTokenHash == hash) && d.RevokedAtUtc == null, ct)
            ?? throw new AccessDeniedException();
        var boardIds = device.Rotation.Prepend(device.DashboardId ?? Guid.Empty).ToList();
        var boards = await db.Dashboards.AsNoTracking().Where(b => b.FamilyId == device.FamilyId && boardIds.Contains(b.Id)).ToListAsync(ct);
        var shows = boards.Any(b => Shown(b, device.SharedSpace).Any(w => w.Kind == "photos"));
        var known = shows && await db.FamilyPhotos.AnyAsync(p => p.Id == query.PhotoId && p.FamilyId == device.FamilyId, ct);
        return (known ? store.Open(device.FamilyId, query.PhotoId) : null) ?? throw new NotFoundException("photo.not_found");
    }

    private static IEnumerable<WidgetPlacement> Shown(Dashboard board, bool shared)
    {
        var (widgets, layouts) = WidgetPrivacy.Visible(board, shared);
        return widgets.Concat(layouts.SelectMany(l => l.Widgets));
    }
}
