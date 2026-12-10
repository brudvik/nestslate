using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;
using NestSlate.Domain.SmartHome;

namespace NestSlate.Application.SmartHome;

/// <summary>A family's connection as the portal shows it; the key is never sent back.</summary>
/// <param name="Provider">The system.</param>
/// <param name="BaseUrl">Where it answers.</param>
/// <param name="UpdatedAtUtc">When it was set up last.</param>
public sealed record SmartHomeConnectionView(SmartHomeProvider Provider, string BaseUrl, DateTime UpdatedAtUtc);

/// <summary>The family's smart-home connections. Any member may see that they exist, for Studio.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="ActorId">The member asking.</param>
public sealed record ListSmartHome(Guid FamilyId, Guid ActorId) : IQuery<IReadOnlyList<SmartHomeConnectionView>>;

internal sealed class ListSmartHomeHandler(INestSlateDb db) : IQueryHandler<ListSmartHome, IReadOnlyList<SmartHomeConnectionView>>
{
    public async Task<IReadOnlyList<SmartHomeConnectionView>> Handle(ListSmartHome query, CancellationToken ct)
    {
        await db.ForMemberAsync(query.FamilyId, query.ActorId, ct);
        return await db.SmartHomeConnections.AsNoTracking().Where(c => c.FamilyId == query.FamilyId).OrderBy(c => c.Provider)
            .Select(c => new SmartHomeConnectionView(c.Provider, c.BaseUrl, c.UpdatedAtUtc)).ToListAsync(ct);
    }
}
