using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;

namespace NestSlate.Application.Messages;

/// <summary>A webhook as the portal lists it; the token is never shown again.</summary>
/// <param name="Id">The webhook.</param>
/// <param name="Name">Its name.</param>
/// <param name="CreatedAtUtc">When it was made.</param>
/// <param name="LastUsedAtUtc">When it last posted.</param>
public sealed record MessageHookView(Guid Id, string Name, DateTime CreatedAtUtc, DateTime? LastUsedAtUtc);

/// <summary>The family's webhooks. Family administrators only.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="ActorId">The administrator.</param>
public sealed record ListMessageHooks(Guid FamilyId, Guid ActorId) : IQuery<IReadOnlyList<MessageHookView>>;

internal sealed class ListMessageHooksHandler(INestSlateDb db) : IQueryHandler<ListMessageHooks, IReadOnlyList<MessageHookView>>
{
    public async Task<IReadOnlyList<MessageHookView>> Handle(ListMessageHooks query, CancellationToken ct)
    {
        await db.ForAdminAsync(query.FamilyId, query.ActorId, ct);
        return await db.MessageHooks.AsNoTracking().Where(h => h.FamilyId == query.FamilyId).OrderBy(h => h.CreatedAtUtc)
            .Select(h => new MessageHookView(h.Id, h.Name, h.CreatedAtUtc, h.LastUsedAtUtc)).ToListAsync(ct);
    }
}
