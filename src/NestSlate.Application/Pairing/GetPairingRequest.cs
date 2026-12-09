using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;

namespace NestSlate.Application.Pairing;

/// <summary>A family the approver can connect the display to.</summary>
/// <param name="Id">The family.</param>
/// <param name="Name">Its name.</param>
public sealed record PairingFamily(Guid Id, string Name);

/// <summary>What the approver sees before connecting a display.</summary>
/// <param name="Code">The code, formatted, to compare with the screen.</param>
/// <param name="DeviceInfo">Browser and platform the display reported.</param>
/// <param name="ExpiresAtUtc">When the code stops working.</param>
/// <param name="Problem">Why it cannot be approved (<c>pairing.used</c>, <c>pairing.expired</c>), or <c>null</c>.</param>
/// <param name="Families">The approver's families.</param>
public sealed record PairingRequestView(string Code, string DeviceInfo, DateTime ExpiresAtUtc, string? Problem,
    IReadOnlyList<PairingFamily> Families);

/// <summary>Looks up a pairing request by its code, for a signed-in person.</summary>
/// <param name="Code">The code as typed or scanned.</param>
/// <param name="ActorId">Who is asking.</param>
public sealed record GetPairingRequest(string Code, Guid ActorId) : IQuery<PairingRequestView>;

/// <summary>Handles <see cref="GetPairingRequest"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="clock">The current time.</param>
internal sealed class GetPairingRequestHandler(INestSlateDb db, IClock clock) : IQueryHandler<GetPairingRequest, PairingRequestView>
{
    /// <inheritdoc />
    public async Task<PairingRequestView> Handle(GetPairingRequest query, CancellationToken ct)
    {
        var code = PairingCode.Normalize(query.Code) ?? throw new NotFoundException("pairing.not_found");
        var hash = PairingCode.Hash(code);
        var session = await db.PairingSessions.AsNoTracking().SingleOrDefaultAsync(s => s.CodeHash == hash, ct)
            ?? throw new NotFoundException("pairing.not_found");
        var families = await (from m in db.FamilyMembers
                              join f in db.Families on m.FamilyId equals f.Id
                              where m.UserId == query.ActorId
                              orderby f.Name
                              select new PairingFamily(f.Id, f.Name)).ToListAsync(ct);
        return new PairingRequestView(PairingCode.Format(code), session.DeviceInfo, session.ExpiresAtUtc, session.Problem(clock.UtcNow), families);
    }
}
