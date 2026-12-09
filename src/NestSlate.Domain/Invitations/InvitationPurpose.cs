namespace NestSlate.Domain.Invitations;

/// <summary>What accepting an invitation gives.</summary>
public enum InvitationPurpose
{
    /// <summary>Joins one family with the invitation's role. Created by a family administrator.</summary>
    FamilyMember = 0,

    /// <summary>Becomes a family administrator, who may create families. Created by the site administrator.</summary>
    FamilyAdministrator = 1,
}
