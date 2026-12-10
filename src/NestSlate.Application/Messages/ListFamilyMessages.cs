using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;

namespace NestSlate.Application.Messages;

/// <summary>The family's messages, newest first, for a member.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="ActorId">Who asks.</param>
public sealed record ListFamilyMessages(Guid FamilyId, Guid ActorId) : IQuery<IReadOnlyList<FamilyMessageView>>;

/// <summary>A message as the portal shows it.</summary>
/// <param name="Id">The message.</param>
/// <param name="Text">The message.</param>
/// <param name="AuthorName">Who posted it, or <c>null</c> when they have left the family.</param>
/// <param name="PostedAtUtc">When.</param>
/// <param name="CanDelete">Whether the one asking may remove it (its author or an administrator).</param>
public sealed record FamilyMessageView(Guid Id, string Text, string? AuthorName, DateTime PostedAtUtc, bool CanDelete);

/// <summary>Handles <see cref="ListFamilyMessages"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="people">Members' names.</param>
internal sealed class ListFamilyMessagesHandler(INestSlateDb db, IPeopleDirectory people) : IQueryHandler<ListFamilyMessages, IReadOnlyList<FamilyMessageView>>
{
    /// <summary>Most messages listed; older ones are still there until someone removes them.</summary>
    private const int MaxListed = 100;

    /// <inheritdoc />
    public async Task<IReadOnlyList<FamilyMessageView>> Handle(ListFamilyMessages query, CancellationToken ct)
    {
        var family = await db.ForMemberAsync(query.FamilyId, query.ActorId, ct);
        var isAdmin = family.IsAdmin(query.ActorId);
        var names = (await people.FamilyMembersAsync(query.FamilyId, ct)).ToDictionary(m => m.UserId, m => m.DisplayName);
        var messages = await db.FamilyMessages.AsNoTracking().Where(m => m.FamilyId == query.FamilyId)
            .OrderByDescending(m => m.PostedAtUtc).Take(MaxListed).ToListAsync(ct);
        return messages.Select(m => new FamilyMessageView(m.Id, m.Text, names.GetValueOrDefault(m.AuthorId), m.PostedAtUtc,
            isAdmin || m.AuthorId == query.ActorId)).ToList();
    }
}
