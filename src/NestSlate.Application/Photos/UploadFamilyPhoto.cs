using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Display;
using NestSlate.Application.Families;
using NestSlate.Domain.Common;
using NestSlate.Domain.Photos;

namespace NestSlate.Application.Photos;

/// <summary>Adds a photo to the family's photos. Any member may; the file must be a JPEG within the limits.</summary>
/// <param name="PhotoId">The new photo's id.</param>
/// <param name="FamilyId">The family.</param>
/// <param name="Jpeg">The picture, already scaled down by the portal.</param>
/// <param name="ActorId">The member adding it.</param>
public sealed record UploadFamilyPhoto(Guid PhotoId, Guid FamilyId, ReadOnlyMemory<byte> Jpeg, Guid ActorId) : ICommand;

internal sealed class UploadFamilyPhotoHandler(INestSlateDb db, IPhotoStore store, IClock clock, IDisplayNotifier displays)
    : ICommandHandler<UploadFamilyPhoto>
{
    public async Task Handle(UploadFamilyPhoto command, CancellationToken ct)
    {
        await db.ForMemberAsync(command.FamilyId, command.ActorId, ct);
        var size = Jpeg.Read(command.Jpeg.Span);
        if (await db.FamilyPhotos.CountAsync(p => p.FamilyId == command.FamilyId, ct) >= FamilyPhoto.MaxPerFamily)
            throw new DomainException("photo.full");
        // The file first: a row without a file would show as a gap, a file without a row is never served.
        await store.SaveAsync(command.FamilyId, command.PhotoId, command.Jpeg, ct);
        db.FamilyPhotos.Add(new FamilyPhoto(command.PhotoId, command.FamilyId, command.ActorId, size, command.Jpeg.Length, clock.UtcNow));
        await db.SaveChangesAsync(ct);
        await displays.FamilyContentChangedAsync(db, command.FamilyId, ct);
    }
}
