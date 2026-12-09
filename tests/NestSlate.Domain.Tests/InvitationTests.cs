using NestSlate.Domain.Common;
using NestSlate.Domain.Families;
using NestSlate.Domain.Invitations;

namespace NestSlate.Domain.Tests;

/// <summary>Invitations: used once, expire, can be revoked, and family invitations need a family.</summary>
public class InvitationTests
{
    private static readonly DateTime Now = new(2026, 12, 9, 8, 0, 0, DateTimeKind.Utc);

    private static Invitation NewInvitation() =>
        new(Guid.CreateVersion7(), InvitationPurpose.FamilyMember, Guid.CreateVersion7(), FamilyRole.Member, new byte[32], null, Guid.CreateVersion7(), Now);

    /// <summary>An invitation works once.</summary>
    [Fact]
    public void Works_once()
    {
        var invitation = NewInvitation();
        invitation.Accept(Guid.CreateVersion7(), Now.AddHours(1));
        Assert.Equal("invitation.used", Assert.Throws<DomainException>(() => invitation.Accept(Guid.CreateVersion7(), Now.AddHours(2))).Code);
    }

    /// <summary>After seven days it no longer works.</summary>
    [Fact]
    public void Expires_after_seven_days()
    {
        var invitation = NewInvitation();
        Assert.Null(invitation.Problem(Now.AddDays(7).AddSeconds(-1)));
        Assert.Equal("invitation.expired", invitation.Problem(Now.AddDays(7)));
    }

    /// <summary>A revoked invitation cannot be accepted; a used one cannot be revoked.</summary>
    [Fact]
    public void Revoking_and_using_exclude_each_other()
    {
        var revoked = NewInvitation();
        revoked.Revoke(Now);
        revoked.Revoke(Now.AddMinutes(1));
        Assert.Equal(Now, revoked.RevokedAtUtc);
        Assert.Equal("invitation.revoked", Assert.Throws<DomainException>(() => revoked.Accept(Guid.CreateVersion7(), Now)).Code);

        var used = NewInvitation();
        used.Accept(Guid.CreateVersion7(), Now);
        Assert.Equal("invitation.used", Assert.Throws<DomainException>(() => used.Revoke(Now)).Code);
    }

    /// <summary>A family invitation needs a family; an administrator invitation has none and always means administrator.</summary>
    [Fact]
    public void Purpose_decides_family_and_role()
    {
        Assert.Equal("invitation.family_required", Assert.Throws<DomainException>(() =>
            new Invitation(Guid.CreateVersion7(), InvitationPurpose.FamilyMember, null, FamilyRole.Member, new byte[32], null, Guid.Empty, Now)).Code);

        var admin = new Invitation(Guid.CreateVersion7(), InvitationPurpose.FamilyAdministrator, Guid.CreateVersion7(), FamilyRole.Member,
            new byte[32], " a@b.no ", Guid.Empty, Now);
        Assert.Null(admin.FamilyId);
        Assert.Equal(FamilyRole.Admin, admin.Role);
        Assert.Equal("a@b.no", admin.Email);
    }
}
