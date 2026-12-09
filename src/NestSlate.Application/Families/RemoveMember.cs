using NestSlate.Application.Abstractions;

namespace NestSlate.Application.Families;

/// <summary>
/// Removes someone from a family. Administrators may remove anyone; anyone may leave (remove themselves). The last
/// administrator can do neither, so the family is never without one.
/// </summary>
/// <param name="FamilyId">The family.</param>
/// <param name="UserId">The member to remove.</param>
/// <param name="ActorId">Who is removing.</param>
public sealed record RemoveMember(Guid FamilyId, Guid UserId, Guid ActorId) : ICommand;

/// <summary>Handles <see cref="RemoveMember"/>.</summary>
/// <param name="db">The write model.</param>
internal sealed class RemoveMemberHandler(INestSlateDb db) : ICommandHandler<RemoveMember>
{
    /// <inheritdoc />
    public async Task Handle(RemoveMember command, CancellationToken ct)
    {
        var family = command.UserId == command.ActorId
            ? await db.ForMemberAsync(command.FamilyId, command.ActorId, ct)
            : await db.ForAdminAsync(command.FamilyId, command.ActorId, ct);
        family.RemoveMember(command.UserId);
        await db.SaveChangesAsync(ct);
    }
}
