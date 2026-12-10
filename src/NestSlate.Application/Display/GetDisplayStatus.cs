using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;

namespace NestSlate.Application.Display;

/// <summary>Where a display stands, judged from the token it holds.</summary>
public enum DisplayState
{
    /// <summary>The token is not known: the display should start pairing.</summary>
    Unknown = 0,

    /// <summary>Waiting for a family member to approve the code.</summary>
    Pairing = 1,

    /// <summary>The code ran out before anyone approved it: start again with a new code.</summary>
    Expired = 2,

    /// <summary>Connected to a family.</summary>
    Paired = 3,

    /// <summary>Access was revoked: forget the token and start again.</summary>
    Revoked = 4,
}

/// <summary>What a display needs to know about itself.</summary>
/// <param name="State">Where it stands.</param>
/// <param name="SessionId">The pairing session, while pairing.</param>
/// <param name="ExpiresAtUtc">When the pairing code stops working, while pairing.</param>
/// <param name="DeviceId">The device, once paired.</param>
/// <param name="DeviceName">The display's name, once paired.</param>
/// <param name="FamilyName">The family's name, once paired.</param>
/// <param name="Locale">The display's language (its own, else the family's), once paired.</param>
/// <param name="TimeZone">The display's time zone (its own, else the family's), once paired.</param>
/// <param name="Night">What the display does at night, and when, once paired.</param>
/// <param name="TokenDue">Whether the display should fetch a new token (<c>POST /api/display/token</c>); it is due every 30 days.</param>
public sealed record DisplayStatus(DisplayState State, Guid? SessionId = null, DateTime? ExpiresAtUtc = null, Guid? DeviceId = null,
    string? DeviceName = null, string? FamilyName = null, string? Locale = null, string? TimeZone = null, Devices.NightView? Night = null, bool TokenDue = false);

/// <summary>A display asks where it stands, with its device token.</summary>
/// <param name="Token">The device token, or <c>null</c> when the display has none.</param>
public sealed record GetDisplayStatus(string? Token) : IQuery<DisplayStatus>;

/// <summary>Handles <see cref="GetDisplayStatus"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="clock">The current time.</param>
internal sealed class GetDisplayStatusHandler(INestSlateDb db, IClock clock) : IQueryHandler<GetDisplayStatus, DisplayStatus>
{
    /// <inheritdoc />
    public async Task<DisplayStatus> Handle(GetDisplayStatus query, CancellationToken ct)
    {
        if (!SecretToken.IsWellFormed(query.Token)) return new DisplayStatus(DisplayState.Unknown);
        var hash = SecretToken.Hash(query.Token!);

        var device = await (from d in db.Devices.AsNoTracking()
                            join f in db.Families on d.FamilyId equals f.Id
                            where d.TokenHash == hash || d.PendingTokenHash == hash
                            select new { d.Id, d.Name, d.RevokedAtUtc, Family = f.Name, Locale = d.Locale ?? f.Locale, TimeZone = d.TimeZone ?? f.TimeZone,
                                d.Night, d.NightStartMinute, d.NightEndMinute, d.TokenIssuedAtUtc }).SingleOrDefaultAsync(ct);
        if (device is not null)
        {
            return device.RevokedAtUtc is null
                ? new DisplayStatus(DisplayState.Paired, DeviceId: device.Id, DeviceName: device.Name, FamilyName: device.Family,
                    Locale: device.Locale, TimeZone: device.TimeZone,
                    Night: new Devices.NightView(device.Night, device.NightStartMinute, device.NightEndMinute),
                    TokenDue: clock.UtcNow - device.TokenIssuedAtUtc >= Domain.Devices.Device.TokenLifetime)
                : new DisplayStatus(DisplayState.Revoked);
        }

        var session = await db.PairingSessions.AsNoTracking().SingleOrDefaultAsync(s => s.TokenHash == hash, ct);
        if (session is null) return new DisplayStatus(DisplayState.Unknown);
        // Approved, but the device is gone (its family was deleted): nothing left to show.
        if (session.ApprovedAtUtc is not null) return new DisplayStatus(DisplayState.Revoked);
        return clock.UtcNow < session.ExpiresAtUtc
            ? new DisplayStatus(DisplayState.Pairing, SessionId: session.Id, ExpiresAtUtc: session.ExpiresAtUtc)
            : new DisplayStatus(DisplayState.Expired);
    }
}
