using NestSlate.Domain.Common;

namespace NestSlate.Domain.Families;

/// <summary>
/// A family: the boundary for all family content. Every family-owned table carries <c>FamilyId</c>, and queries are
/// filtered on it, so data can never leak between families. The family owns its memberships and keeps their rules:
/// one membership per person, and always at least one administrator.
/// </summary>
public sealed class Family : AggregateRoot
{
    private readonly List<FamilyMember> _members = [];

    /// <summary>For EF Core materialisation only.</summary>
    private Family() { }

    /// <summary>Creates a family; the family administrator who creates it becomes its first administrator.</summary>
    /// <param name="id">The family's id, chosen by the caller (UUIDv7) so it can be returned without a query.</param>
    /// <param name="name">Display name, for example «Familien Berg». Trimmed; 1–120 characters.</param>
    /// <param name="ownerId">The family administrator who creates and owns the family.</param>
    /// <param name="createdAtUtc">When the family was created.</param>
    /// <param name="timeZone">IANA time zone used for calendars and displays.</param>
    /// <param name="locale">Default language for the family's displays: <c>nb</c> or <c>en</c>.</param>
    public Family(Guid id, string name, Guid ownerId, DateTime createdAtUtc, string timeZone = "Europe/Oslo", string locale = "nb")
    {
        Id = id;
        Rename(name);
        OwnerId = ownerId;
        CreatedAtUtc = createdAtUtc;
        TimeZone = timeZone;
        Locale = locale is "en" ? "en" : "nb";
        _members.Add(new FamilyMember(Id, ownerId, FamilyRole.Admin, createdAtUtc));
    }

    /// <summary>Display name of the family.</summary>
    public string Name { get; private set; } = "";

    /// <summary>The family administrator who created and owns the family.</summary>
    public Guid OwnerId { get; private set; }

    /// <summary>When the family was created, in UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>IANA time zone, for example <c>Europe/Oslo</c>.</summary>
    public string TimeZone { get; private set; } = "Europe/Oslo";

    /// <summary>Default language for displays: <c>nb</c> or <c>en</c>.</summary>
    public string Locale { get; private set; } = "nb";

    /// <summary>The family's members.</summary>
    public IReadOnlyList<FamilyMember> Members => _members;

    /// <summary>Renames the family.</summary>
    /// <param name="name">The new name; trimmed, 1–120 characters.</param>
    /// <exception cref="DomainException"><c>family.name_required</c> or <c>family.name_too_long</c>.</exception>
    public void Rename(string name)
    {
        var trimmed = name?.Trim() ?? "";
        if (trimmed.Length == 0) throw new DomainException("family.name_required");
        if (trimmed.Length > 120) throw new DomainException("family.name_too_long");
        Name = trimmed;
    }

    /// <summary>The membership of an account, or <c>null</c> when the person is not a member.</summary>
    /// <param name="userId">The account.</param>
    /// <returns>The membership.</returns>
    public FamilyMember? MemberFor(Guid userId) => _members.FirstOrDefault(m => m.UserId == userId);

    /// <summary>Whether the account is an administrator of this family.</summary>
    /// <param name="userId">The account.</param>
    /// <returns><c>true</c> for a family administrator.</returns>
    public bool IsAdmin(Guid userId) => MemberFor(userId)?.Role == FamilyRole.Admin;

    /// <summary>Adds a member, for example when an invitation is accepted.</summary>
    /// <param name="userId">The new member's account.</param>
    /// <param name="role">The role from the invitation.</param>
    /// <param name="nowUtc">When the person joined.</param>
    /// <exception cref="DomainException"><c>family.already_member</c>.</exception>
    public void AddMember(Guid userId, FamilyRole role, DateTime nowUtc)
    {
        if (MemberFor(userId) is not null) throw new DomainException("family.already_member");
        _members.Add(new FamilyMember(Id, userId, role, nowUtc));
    }

    /// <summary>Removes a member. The last administrator cannot be removed, so a family is never without one.</summary>
    /// <param name="userId">The member to remove.</param>
    /// <exception cref="DomainException"><c>family.not_member</c> or <c>family.last_admin</c>.</exception>
    public void RemoveMember(Guid userId)
    {
        var member = MemberFor(userId) ?? throw new DomainException("family.not_member");
        if (member.Role == FamilyRole.Admin && _members.Count(m => m.Role == FamilyRole.Admin) == 1)
        {
            throw new DomainException("family.last_admin");
        }
        _members.Remove(member);
    }

    /// <summary>Changes a member's role; the last administrator cannot become a plain member.</summary>
    /// <param name="userId">The member.</param>
    /// <param name="role">The new role.</param>
    /// <exception cref="DomainException"><c>family.not_member</c> or <c>family.last_admin</c>.</exception>
    public void ChangeRole(Guid userId, FamilyRole role)
    {
        var member = MemberFor(userId) ?? throw new DomainException("family.not_member");
        if (member.Role == FamilyRole.Admin && role != FamilyRole.Admin && _members.Count(m => m.Role == FamilyRole.Admin) == 1)
        {
            throw new DomainException("family.last_admin");
        }
        member.Role = role;
    }
}
