using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;

namespace NestSlate.Application.Photos;

/// <summary>A family photo as the portal lists it.</summary>
/// <param name="Id">The photo.</param>
/// <param name="UploadedBy">Who added it, by name; null if they have left the family.</param>
/// <param name="UploadedAtUtc">When.</param>
/// <param name="Width">Width in pixels.</param>
/// <param name="Height">Height in pixels.</param>
/// <param name="CanDelete">Whether the asking member may remove it.</param>
public sealed record FamilyPhotoView(Guid Id, string? UploadedBy, DateTime UploadedAtUtc, int Width, int Height, bool CanDelete);

/// <summary>The family's photos, newest first.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="ActorId">The member asking.</param>
public sealed record ListFamilyPhotos(Guid FamilyId, Guid ActorId) : IQuery<IReadOnlyList<FamilyPhotoView>>;

internal sealed class ListFamilyPhotosHandler(INestSlateDb db, IPeopleDirectory people) : IQueryHandler<ListFamilyPhotos, IReadOnlyList<FamilyPhotoView>>
{
    public async Task<IReadOnlyList<FamilyPhotoView>> Handle(ListFamilyPhotos query, CancellationToken ct)
    {
        var family = await db.ForMemberAsync(query.FamilyId, query.ActorId, ct);
        var names = (await people.FamilyMembersAsync(query.FamilyId, ct)).ToDictionary(m => m.UserId, m => m.DisplayName);
        var photos = await db.FamilyPhotos.AsNoTracking().Where(p => p.FamilyId == query.FamilyId)
            .OrderByDescending(p => p.UploadedAtUtc).ToListAsync(ct);
        return photos.Select(p => new FamilyPhotoView(p.Id, names.GetValueOrDefault(p.UploadedBy), p.UploadedAtUtc, p.Width, p.Height,
            p.UploadedBy == query.ActorId || family.IsAdmin(query.ActorId))).ToList();
    }
}
