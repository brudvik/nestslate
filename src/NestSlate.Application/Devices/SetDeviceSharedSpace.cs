using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;

namespace NestSlate.Application.Devices;

/// <summary>
/// Marks a display as standing in a shared space, where widgets marked private are hidden. Family administrators and
/// whoever paired the display may change it, as with its board.
/// </summary>
/// <param name="FamilyId">The family.</param>
/// <param name="DeviceId">The display.</param>
/// <param name="Shared">Whether guests can see the display.</param>
/// <param name="ActorId">The user making the change.</param>
public sealed record SetDeviceSharedSpace(Guid FamilyId, Guid DeviceId, bool Shared, Guid ActorId) : ICommand;

internal sealed class SetDeviceSharedSpaceHandler(INestSlateDb db, IDisplayNotifier displays) : ICommandHandler<SetDeviceSharedSpace>
{
    public async Task Handle(SetDeviceSharedSpace command, CancellationToken ct)
    {
        var family = await db.ForMemberAsync(command.FamilyId, command.ActorId, ct);
        var device = await db.Devices.SingleOrDefaultAsync(d => d.Id == command.DeviceId && d.FamilyId == command.FamilyId && d.RevokedAtUtc == null, ct)
            ?? throw new NotFoundException("device.not_found");
        if (!family.IsAdmin(command.ActorId) && device.PairedBy != command.ActorId) throw new AccessDeniedException();
        device.PlaceInSharedSpace(command.Shared);
        await db.SaveChangesAsync(ct);
        // The display fetches its board again and private widgets go (or come back) at once.
        await displays.BoardChangedAsync([device.Id], ct);
    }
}
