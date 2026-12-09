using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using NestSlate.Api.Auth;
using NestSlate.Api.Invitations;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Invitations;
using NestSlate.Domain.Families;
using NestSlate.Domain.Invitations;
using NestSlate.Infrastructure.Identity;

namespace NestSlate.Api.Admin;

/// <summary>Invites a family administrator.</summary>
/// <param name="Email">Optional address; the invitation is e-mailed when an e-mail server is configured.</param>
public sealed record InviteFamilyAdminRequest(string? Email);

/// <summary>
/// NestSlate Admin: family administrators. The site administrator invites them (link, QR code or e-mail) and sees
/// who they are, never what is in their families. Passkey session required.
/// </summary>
public static class FamilyAdminEndpoints
{
    /// <summary>Maps <c>/api/admin/family-admins</c>.</summary>
    /// <param name="app">The route builder.</param>
    public static void MapFamilyAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/family-admins").RequireAuthorization(AuthClaims.SiteAdminPolicy);
        group.MapGet("/", (IDispatcher d, CancellationToken ct) =>
            d.Query<ListFamilyAdministrators, FamilyAdministratorOverview>(new ListFamilyAdministrators(), ct));
        group.MapPost("/invitations", Invite).RequireRateLimiting(Hosting.RateLimits.Auth);
        group.MapDelete("/invitations/{invitationId:guid}", async (Guid invitationId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new RevokeInvitation(invitationId, user.UserId(), AsSiteAdmin: true), ct);
            return Results.NoContent();
        });
        group.MapDelete("/{userId:guid}", RemoveRole);
    }

    /// <summary>Creates an invitation to become a family administrator and returns its link (shown once).</summary>
    private static async Task<IResult> Invite(InviteFamilyAdminRequest r, ClaimsPrincipal user, IDispatcher d,
        UserManager<NestSlateUser> users, InvitationLinks links, IEmailSender email, CancellationToken ct)
    {
        var address = string.IsNullOrWhiteSpace(r.Email) ? null : r.Email.Trim();
        if (address is not null && !new EmailAddressAttribute().IsValid(address)) return ApiError.BadRequest("invitation.invalid_email");

        var actor = user.UserId();
        var token = InvitationToken.New();
        var link = links.For(token);
        var sendMail = address is not null && await email.IsConfiguredAsync(ct);
        var admin = await users.FindByIdAsync(actor.ToString());
        var mail = sendMail ? InvitationLinks.Email(InvitationPurpose.FamilyAdministrator, admin?.Locale ?? "nb", admin?.DisplayName ?? "", null, link) : null;

        var id = Guid.CreateVersion7();
        await d.Send(new CreateInvitation(id, InvitationPurpose.FamilyAdministrator, null, FamilyRole.Admin, token, address, mail, actor), ct);
        return Results.Ok(new CreatedInvitation(id, link, DateTime.UtcNow + Invitation.Lifetime, sendMail));
    }

    /// <summary>
    /// Takes the FamilyAdmin role away: the person can no longer create families, but keeps the families and roles
    /// they already have. The account itself is not deleted.
    /// </summary>
    private static async Task<IResult> RemoveRole(Guid userId, UserManager<NestSlateUser> users)
    {
        if (await users.FindByIdAsync(userId.ToString()) is not { } account || !await users.IsInRoleAsync(account, PlatformRoles.FamilyAdmin))
        {
            return Results.NotFound();
        }
        await users.RemoveFromRoleAsync(account, PlatformRoles.FamilyAdmin);
        await users.UpdateSecurityStampAsync(account); // their sessions pick up the change at the next validation
        return Results.NoContent();
    }
}
