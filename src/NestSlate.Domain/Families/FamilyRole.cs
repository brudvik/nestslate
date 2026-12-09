namespace NestSlate.Domain.Families;

/// <summary>A member's role inside one family. Platform roles (site administrator) never grant family access.</summary>
public enum FamilyRole
{
    /// <summary>Sees the family's boards, ticks off lists and tasks, pairs displays and revokes their own.</summary>
    Member = 0,

    /// <summary>Everything a member can, plus inviting and removing members, sources, boards and all displays.</summary>
    Admin = 1,
}
