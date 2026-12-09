using NestSlate.Domain.Common;
using NestSlate.Domain.Families;

namespace NestSlate.Domain.Tests;

/// <summary>A family's membership rules: the creator is an administrator, one membership each, never without an administrator.</summary>
public class FamilyTests
{
    private static readonly DateTime Now = new(2026, 12, 9, 8, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Owner = Guid.CreateVersion7();

    private static Family NewFamily() => new(Guid.CreateVersion7(), " Familien Berg ", Owner, Now);

    /// <summary>The creator is the first administrator, and the name is trimmed.</summary>
    [Fact]
    public void Creator_is_the_first_administrator()
    {
        var family = NewFamily();
        Assert.Equal("Familien Berg", family.Name);
        Assert.True(family.IsAdmin(Owner));
        Assert.Single(family.Members);
    }

    /// <summary>A person can be a member once.</summary>
    [Fact]
    public void A_person_joins_once()
    {
        var family = NewFamily();
        var kid = Guid.CreateVersion7();
        family.AddMember(kid, FamilyRole.Member, Now);
        Assert.Equal("family.already_member", Assert.Throws<DomainException>(() => family.AddMember(kid, FamilyRole.Member, Now)).Code);
    }

    /// <summary>The last administrator can neither leave nor become a plain member.</summary>
    [Fact]
    public void The_last_administrator_stays()
    {
        var family = NewFamily();
        Assert.Equal("family.last_admin", Assert.Throws<DomainException>(() => family.RemoveMember(Owner)).Code);
        Assert.Equal("family.last_admin", Assert.Throws<DomainException>(() => family.ChangeRole(Owner, FamilyRole.Member)).Code);
    }

    /// <summary>With a second administrator, the first may step down.</summary>
    [Fact]
    public void A_second_administrator_frees_the_first()
    {
        var family = NewFamily();
        var partner = Guid.CreateVersion7();
        family.AddMember(partner, FamilyRole.Member, Now);
        family.ChangeRole(partner, FamilyRole.Admin);
        family.RemoveMember(Owner);
        Assert.True(family.IsAdmin(partner));
        Assert.Null(family.MemberFor(Owner));
    }

    /// <summary>A name is required and limited.</summary>
    [Theory]
    [InlineData("  ", "family.name_required")]
    [InlineData(null, "family.name_required")]
    public void Name_is_required(string? name, string code) =>
        Assert.Equal(code, Assert.Throws<DomainException>(() => new Family(Guid.CreateVersion7(), name!, Owner, Now)).Code);
}
