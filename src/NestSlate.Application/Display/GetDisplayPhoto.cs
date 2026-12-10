using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;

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
        var device = await DisplayDevice.ByTokenAsync(db, query.Token, ct);
        var shows = (await DisplayDevice.VisibleWidgetsAsync(db, device, ct)).Any(w => w.Kind == "photos");
        var known = shows && await db.FamilyPhotos.AnyAsync(p => p.Id == query.PhotoId && p.FamilyId == device.FamilyId, ct);
        return (known ? store.Open(device.FamilyId, query.PhotoId) : null) ?? throw new NotFoundException("photo.not_found");
    }
}
