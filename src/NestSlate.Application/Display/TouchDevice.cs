using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;

namespace NestSlate.Application.Display;

/// <summary>
/// Records that a display was in touch, so the family sees «last seen» in its device list. When it called with the new
/// token it was handed (<see cref="RenewDeviceToken"/>), that token is taken into use and the old one stops working.
/// </summary>
/// <param name="DeviceId">The device.</param>
/// <param name="Token">The token the display called with.</param>
public sealed record TouchDevice(Guid DeviceId, string? Token = null) : ICommand;

/// <summary>Handles <see cref="TouchDevice"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="clock">The current time.</param>
internal sealed class TouchDeviceHandler(INestSlateDb db, IClock clock) : ICommandHandler<TouchDevice>
{
    /// <summary>At most one write per device per interval: displays ask often, the list only needs minutes.</summary>
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    /// <inheritdoc />
    public async Task Handle(TouchDevice command, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var device = await db.Devices.SingleOrDefaultAsync(d => d.Id == command.DeviceId, ct);
        if (device is null || !device.IsActive) return;
        var renewed = SecretToken.IsWellFormed(command.Token) && device.UseToken(SecretToken.Hash(command.Token!), now);
        if (!renewed && now - device.LastSeenUtc < Interval) return;
        device.MarkSeen(now);
        await db.SaveChangesAsync(ct);
    }
}
