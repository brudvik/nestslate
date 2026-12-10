using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Display;
using NestSlate.Application.Families;

namespace NestSlate.Application.Photos;

/// <summary>Removes a photo, file and all. Whoever added it and family administrators may.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="PhotoId">The photo.</param>
/// <param name="ActorId">The member removing it.</param>
public sealed record DeleteFamilyPhoto(Guid FamilyId, Guid PhotoId, Guid ActorId) : ICommand;

internal sealed class DeleteFamilyPhotoHandler(INestSlateDb db, IPhotoStore store, IDisplayNotifier displays) : ICommandHandler<DeleteFamilyPhoto>
{
    public async Task Handle(DeleteFamilyPhoto command, CancellationToken ct)
    {
        var family = await db.ForMemberAsync(command.FamilyId, command.ActorId, ct);
        var photo = await db.FamilyPhotos.SingleOrDefaultAsync(p => p.Id == command.PhotoId && p.FamilyId == command.FamilyId, ct)
            ?? throw new NotFoundException("photo.not_found");
        if (photo.UploadedBy != command.ActorId && !family.IsAdmin(command.ActorId)) throw new AccessDeniedException();
        db.FamilyPhotos.Remove(photo);
        await db.SaveChangesAsync(ct);
        store.Delete(command.FamilyId, command.PhotoId);
        await displays.FamilyContentChangedAsync(db, command.FamilyId, ct);
    }
}
