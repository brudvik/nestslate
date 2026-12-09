using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;
using NestSlate.Domain.Families;
using NestSlate.Domain.Invitations;

namespace NestSlate.Application.Invitations;

/// <summary>The e-mail to send with an invitation, already in the recipient's language and with the link.</summary>
/// <param name="Subject">Subject line.</param>
/// <param name="Body">Plain-text body.</param>
public sealed record InvitationEmail(string Subject, string Body);

/// <summary>
/// Creates an invitation. To a family: the actor must be one of its administrators (checked here). To become a family
/// administrator: only the site administrator may, which the API checks before sending this. The token is made by the
/// caller and shown once; only its hash is stored. When an address and an e-mail are given and an e-mail server is
/// configured, the invitation is also e-mailed; otherwise the link or QR code is the way to share it.
/// </summary>
/// <param name="InvitationId">The new invitation's id.</param>
/// <param name="Purpose">Join a family, or become a family administrator.</param>
/// <param name="FamilyId">The family, for family invitations.</param>
/// <param name="Role">The role in the family.</param>
/// <param name="Token">The secret token in the link.</param>
/// <param name="Email">The address to send it to, or <c>null</c>.</param>
/// <param name="Mail">The e-mail text, or <c>null</c> to not send one.</param>
/// <param name="CreatedBy">Who is inviting.</param>
public sealed record CreateInvitation(Guid InvitationId, InvitationPurpose Purpose, Guid? FamilyId, FamilyRole Role, string Token,
    string? Email, InvitationEmail? Mail, Guid CreatedBy) : ICommand;

/// <summary>Handles <see cref="CreateInvitation"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="email">Sends the e-mail when possible.</param>
/// <param name="clock">The current time.</param>
internal sealed class CreateInvitationHandler(INestSlateDb db, IEmailSender email, IClock clock) : ICommandHandler<CreateInvitation>
{
    /// <inheritdoc />
    public async Task Handle(CreateInvitation command, CancellationToken ct)
    {
        if (command.Purpose == InvitationPurpose.FamilyMember)
        {
            await db.ForAdminAsync(command.FamilyId ?? Guid.Empty, command.CreatedBy, ct);
        }
        var invitation = new Invitation(command.InvitationId, command.Purpose, command.FamilyId, command.Role, InvitationToken.Hash(command.Token),
            command.Email, command.CreatedBy, clock.UtcNow);
        db.Invitations.Add(invitation);
        await db.SaveChangesAsync(ct);

        if (invitation.Email is { } to && command.Mail is { } mail && await email.IsConfiguredAsync(ct))
        {
            await email.SendAsync(new EmailMessage(to, mail.Subject, mail.Body), ct);
        }
    }
}
