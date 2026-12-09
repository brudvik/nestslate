namespace NestSlate.Domain.Families;

/// <summary>
/// A person's membership of a family. Part of the <see cref="Family"/> aggregate: added and removed only through it,
/// so its rules (one membership per person, never without an administrator) always hold.
/// </summary>
public sealed class FamilyMember
{
    /// <summary>For EF Core materialisation only.</summary>
    private FamilyMember() { }

    /// <summary>Creates a membership.</summary>
    /// <param name="familyId">The family.</param>
    /// <param name="userId">The member's account.</param>
    /// <param name="role">The member's role.</param>
    /// <param name="joinedAtUtc">When the person joined.</param>
    internal FamilyMember(Guid familyId, Guid userId, FamilyRole role, DateTime joinedAtUtc)
    {
        FamilyId = familyId;
        UserId = userId;
        Role = role;
        JoinedAtUtc = joinedAtUtc;
    }

    /// <summary>UUIDv7 key.</summary>
    public Guid Id { get; private init; } = Guid.CreateVersion7();

    /// <summary>The family.</summary>
    public Guid FamilyId { get; private set; }

    /// <summary>The member's account.</summary>
    public Guid UserId { get; private set; }

    /// <summary>The member's role in this family.</summary>
    public FamilyRole Role { get; internal set; }

    /// <summary>When the person joined, in UTC.</summary>
    public DateTime JoinedAtUtc { get; private set; }
}
