using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;

namespace NestSlate.Application.Display;

/// <summary>
/// Hands an active display a new token, chosen by the caller and shown to the display once. The old token keeps working
/// until the display calls with the new one (<see cref="TouchDevice"/>), so a reply lost on the way never locks a screen
/// out. A display that asks again before using it gets another, which replaces the first.
/// </summary>
/// <param name="Token">The token the display called with: its current one, or a new one not yet used.</param>
/// <param name="NewToken">The new token.</param>
public sealed record RenewDeviceToken(string? Token, string NewToken) : ICommand;

/// <summary>Handles <see cref="RenewDeviceToken"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="clock">The current time.</param>
internal sealed class RenewDeviceTokenHandler(INestSlateDb db, IClock clock) : ICommandHandler<RenewDeviceToken>
{
    /// <inheritdoc />
    /// <exception cref="AccessDeniedException">The token is not an active device.</exception>
    public async Task Handle(RenewDeviceToken command, CancellationToken ct)
    {
        if (!SecretToken.IsWellFormed(command.Token)) throw new AccessDeniedException();
        var hash = SecretToken.Hash(command.Token!);
        var device = await db.Devices.SingleOrDefaultAsync(d => (d.TokenHash == hash || d.PendingTokenHash == hash) && d.RevokedAtUtc == null, ct)
            ?? throw new AccessDeniedException();
        // Called with a new token not yet used: it becomes the token first, so the one handed out now replaces it.
        device.UseToken(hash, clock.UtcNow);
        device.OfferToken(SecretToken.Hash(command.NewToken));
        await db.SaveChangesAsync(ct);
    }
}
