using Microsoft.AspNetCore.Identity;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;
using NestSlate.Domain.Families;
using NestSlate.Infrastructure.Email;
using NestSlate.Infrastructure.Identity;

namespace NestSlate.Api.Connect;

/// <summary>
/// Tells a family's administrators by e-mail when someone else paired a screen, so a screen nobody expected (a QR code
/// swapped in a hallway) is noticed and can be revoked. Only when e-mail is set up; otherwise the portal's screen list
/// marks new screens. A failed e-mail never undoes the pairing.
/// </summary>
/// <param name="dispatcher">Reads the family.</param>
/// <param name="users">The administrators' languages.</param>
/// <param name="email">Sends the e-mail.</param>
/// <param name="configuration">The portal's address, for the link.</param>
/// <param name="log">Notes a failure, without recipients.</param>
public sealed class NewScreenAlert(IDispatcher dispatcher, UserManager<NestSlateUser> users, IEmailSender email, IConfiguration configuration,
    ILogger<NewScreenAlert> log)
{
    /// <summary>E-mails the family's other administrators about a new screen.</summary>
    /// <param name="familyId">The family.</param>
    /// <param name="screenName">The screen's name.</param>
    /// <param name="actorId">The member who paired it; not told about their own screen.</param>
    /// <param name="ct">Cancellation.</param>
    public async Task SendAsync(Guid familyId, string screenName, Guid actorId, CancellationToken ct)
    {
        try
        {
            if (!await email.IsConfiguredAsync(ct)) return;
            var family = await dispatcher.Query<GetFamily, FamilyDetails>(new GetFamily(familyId, actorId), ct);
            var pairedBy = family.Members.FirstOrDefault(m => m.UserId == actorId)?.DisplayName ?? "";
            var link = $"{(configuration["Portal:Url"] ?? "http://localhost:4200").TrimEnd('/')}/families/{familyId}/screens";
            foreach (var admin in family.Members.Where(m => m.Role == FamilyRole.Admin && m.UserId != actorId))
            {
                var locale = (await users.FindByIdAsync(admin.UserId.ToString()))?.Locale ?? "nb";
                var values = new Dictionary<string, string>
                {
                    ["name"] = admin.DisplayName, ["screen"] = screenName.Trim(), ["member"] = pairedBy, ["family"] = family.Name, ["link"] = link,
                };
                await email.SendAsync(new EmailMessage(admin.Email, EmailTexts.Get(locale, "newScreen.subject", values),
                    EmailTexts.Get(locale, "newScreen.body", values)), ct);
            }
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            // Never the recipients or the text: only that it failed, for which family.
            log.LogWarning(e, "Could not e-mail the administrators of family {FamilyId} about a new screen", familyId);
        }
    }
}
