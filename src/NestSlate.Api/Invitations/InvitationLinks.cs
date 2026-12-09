using NestSlate.Application.Invitations;
using NestSlate.Domain.Invitations;
using NestSlate.Infrastructure.Email;

namespace NestSlate.Api.Invitations;

/// <summary>A new invitation as returned to the person who created it: the only time the link is shown.</summary>
/// <param name="Id">The invitation.</param>
/// <param name="Link">The link to share (also shown as a QR code).</param>
/// <param name="ExpiresAtUtc">When it stops working.</param>
/// <param name="Emailed">Whether it was also sent by e-mail.</param>
public sealed record CreatedInvitation(Guid Id, string Link, DateTime ExpiresAtUtc, bool Emailed);

/// <summary>Builds invitation links (<c>{Portal:Url}/invite/{token}</c>) and the e-mail that carries one.</summary>
/// <param name="configuration">Reads <c>Portal:Url</c>.</param>
public sealed class InvitationLinks(IConfiguration configuration)
{
    /// <summary>The link for a token.</summary>
    /// <param name="token">The secret token.</param>
    /// <returns>The absolute link.</returns>
    public string For(string token) => $"{(configuration["Portal:Url"] ?? "http://localhost:4200").TrimEnd('/')}/invite/{token}";

    /// <summary>The e-mail text, in the inviter's language.</summary>
    /// <param name="purpose">What the invitation gives.</param>
    /// <param name="locale">The inviter's language.</param>
    /// <param name="inviter">The inviter's name.</param>
    /// <param name="family">The family's name, for family invitations.</param>
    /// <param name="link">The link.</param>
    /// <returns>Subject and body.</returns>
    public static InvitationEmail Email(InvitationPurpose purpose, string locale, string inviter, string? family, string link)
    {
        var key = purpose == InvitationPurpose.FamilyMember ? "invitation.member" : "invitation.admin";
        var values = new Dictionary<string, string>
        {
            ["inviter"] = inviter, ["family"] = family ?? "", ["link"] = link, ["days"] = Invitation.Lifetime.Days.ToString(),
        };
        return new InvitationEmail(EmailTexts.Get(locale, key + ".subject", values), EmailTexts.Get(locale, key + ".body", values));
    }
}
