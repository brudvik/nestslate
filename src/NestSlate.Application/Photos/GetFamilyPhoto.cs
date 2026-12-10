using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;

namespace NestSlate.Application.Photos;

/// <summary>A photo's file for a member in the portal.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="PhotoId">The photo.</param>
/// <param name="ActorId">The member asking.</param>
public sealed record GetFamilyPhoto(Guid FamilyId, Guid PhotoId, Guid ActorId) : IQuery<Stream>;

internal sealed class GetFamilyPhotoHandler(INestSlateDb db, IPhotoStore store) : IQueryHandler<GetFamilyPhoto, Stream>
{
    public async Task<Stream> Handle(GetFamilyPhoto query, CancellationToken ct)
    {
        await db.ForMemberAsync(query.FamilyId, query.ActorId, ct);
        var known = await db.FamilyPhotos.AnyAsync(p => p.Id == query.PhotoId && p.FamilyId == query.FamilyId, ct);
        return (known ? store.Open(query.FamilyId, query.PhotoId) : null) ?? throw new NotFoundException("photo.not_found");
    }
}
