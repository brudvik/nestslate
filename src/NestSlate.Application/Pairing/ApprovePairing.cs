using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;
using NestSlate.Domain.Devices;

namespace NestSlate.Application.Pairing;

/// <summary>
/// A family member confirms that the code matches the screen and connects the display to a family. Any member may
/// connect a display; the display then holds a working device token.
/// </summary>
/// <param name="Code">The code as typed or scanned.</param>
/// <param name="DeviceId">The new device (UUIDv7).</param>
/// <param name="FamilyId">The family the display joins; the actor must be a member.</param>
/// <param name="Name">The display's name, for example «Kitchen».</param>
/// <param name="ActorId">Who approves.</param>
public sealed record ApprovePairing(string Code, Guid DeviceId, Guid FamilyId, string Name, Guid ActorId) : ICommand;

/// <summary>Handles <see cref="ApprovePairing"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="clock">The current time.</param>
/// <param name="displays">Tells the waiting display.</param>
internal sealed class ApprovePairingHandler(INestSlateDb db, IClock clock, IDisplayNotifier displays) : ICommandHandler<ApprovePairing>
{
    /// <inheritdoc />
    public async Task Handle(ApprovePairing command, CancellationToken ct)
    {
        var code = PairingCode.Normalize(command.Code) ?? throw new NotFoundException("pairing.not_found");
        var hash = PairingCode.Hash(code);
        var session = await db.PairingSessions.SingleOrDefaultAsync(s => s.CodeHash == hash, ct)
            ?? throw new NotFoundException("pairing.not_found");
        await db.ForMemberAsync(command.FamilyId, command.ActorId, ct);

        var now = clock.UtcNow;
        session.Approve(command.DeviceId, command.ActorId, now);
        db.Devices.Add(new Device(command.DeviceId, command.FamilyId, null, command.Name, session.TokenHash, command.ActorId, now));
        await db.SaveChangesAsync(ct);
        await displays.PairedAsync(session.Id, ct);
    }
}
