using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Domain.Pairing;

namespace NestSlate.Application.Pairing;

/// <summary>
/// A display without a device token asks to be connected. The caller makes the code and the display's future device
/// token, and gives both to the display; only their hashes are stored.
/// </summary>
/// <param name="SessionId">The new session (UUIDv7).</param>
/// <param name="Code">The pairing code from <see cref="PairingCode.New"/>.</param>
/// <param name="Token">The device token from <see cref="SecretToken.New"/>.</param>
/// <param name="DeviceInfo">Browser and platform reported by the display.</param>
public sealed record StartPairing(Guid SessionId, string Code, string Token, string DeviceInfo) : ICommand;

/// <summary>Handles <see cref="StartPairing"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="clock">The current time.</param>
internal sealed class StartPairingHandler(INestSlateDb db, IClock clock) : ICommandHandler<StartPairing>
{
    /// <inheritdoc />
    public async Task Handle(StartPairing command, CancellationToken ct)
    {
        var now = clock.UtcNow;
        // Sessions are worthless after a day (approved ones live on as devices), so each new one sweeps the old.
        await db.PairingSessions.Where(s => s.ExpiresAtUtc < now.AddDays(-1)).ExecuteDeleteAsync(ct);
        var code = PairingCode.Normalize(command.Code) ?? throw new ArgumentException("Not a pairing code.", nameof(command));
        db.PairingSessions.Add(new PairingSession(command.SessionId, PairingCode.Hash(code), SecretToken.Hash(command.Token),
            command.DeviceInfo, now));
        await db.SaveChangesAsync(ct);
    }
}
