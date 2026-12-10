using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;
using NestSlate.Domain.Common;

namespace NestSlate.Application.SmartHome;

/// <summary>Something a smart-home widget can show, for Studio's picker.</summary>
/// <param name="Ref">The reference to store in the widget, such as <c>homey:…</c> or <c>ha:…</c>.</param>
/// <param name="Name">The name.</param>
/// <param name="Zone">The room, if known.</param>
/// <param name="Kind">The kind, see <see cref="SmartHomeEntity.Kind"/>.</param>
/// <param name="Switchable">Whether a screen allowed to may switch it.</param>
public sealed record SmartHomeEntityView(string Ref, string Name, string? Zone, string Kind, bool Switchable);

/// <summary>Everything the family's systems offer, for choosing in Studio. Any member may ask.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="ActorId">The member asking.</param>
public sealed record ListSmartHomeEntities(Guid FamilyId, Guid ActorId) : IQuery<IReadOnlyList<SmartHomeEntityView>>;

internal sealed class ListSmartHomeEntitiesHandler(INestSlateDb db, ISmartHomeGateway gateway, ISecretProtector protector)
    : IQueryHandler<ListSmartHomeEntities, IReadOnlyList<SmartHomeEntityView>>
{
    public async Task<IReadOnlyList<SmartHomeEntityView>> Handle(ListSmartHomeEntities query, CancellationToken ct)
    {
        await db.ForMemberAsync(query.FamilyId, query.ActorId, ct);
        var result = new List<SmartHomeEntityView>();
        foreach (var target in (await SmartHomeAccess.TargetsAsync(db, protector, query.FamilyId, ct)).Values)
        {
            IReadOnlyList<SmartHomeEntity> entities;
            try
            {
                entities = await gateway.EntitiesAsync(target, fresh: false, ct);
            }
            catch (SmartHomeException e)
            {
                throw new DomainException(e.Code);
            }
            var prefix = SmartHomeAccess.Prefix(target.Provider);
            result.AddRange(entities.Select(e => new SmartHomeEntityView($"{prefix}:{e.Id}", e.Name, e.Zone, e.Kind, e.Switchable)));
        }
        return result.OrderBy(e => e.Zone ?? "￿", StringComparer.CurrentCulture).ThenBy(e => e.Name, StringComparer.CurrentCulture).ToList();
    }
}
