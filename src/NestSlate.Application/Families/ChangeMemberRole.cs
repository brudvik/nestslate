using NestSlate.Application.Abstractions;
using NestSlate.Domain.Families;

namespace NestSlate.Application.Families;

/// <summary>Makes a member an administrator, or an administrator a member. Administrators only.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="UserId">The member.</param>
/// <param name="Role">The new role.</param>
/// <param name="ActorId">Who is changing it; must be an administrator.</param>
public sealed record ChangeMemberRole(Guid FamilyId, Guid UserId, FamilyRole Role, Guid ActorId) : ICommand;

/// <summary>Handles <see cref="ChangeMemberRole"/>.</summary>
/// <param name="db">The write model.</param>
internal sealed class ChangeMemberRoleHandler(INestSlateDb db) : ICommandHandler<ChangeMemberRole>
{
    /// <inheritdoc />
    public async Task Handle(ChangeMemberRole command, CancellationToken ct)
    {
        var family = await db.ForAdminAsync(command.FamilyId, command.ActorId, ct);
        family.ChangeRole(command.UserId, command.Role);
        await db.SaveChangesAsync(ct);
    }
}
