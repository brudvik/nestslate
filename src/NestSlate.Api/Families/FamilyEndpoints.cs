using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using NestSlate.Api.Auth;
using NestSlate.Api.Invitations;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;
using NestSlate.Application.Invitations;
using NestSlate.Domain.Families;
using NestSlate.Domain.Invitations;
using NestSlate.Infrastructure.Identity;

namespace NestSlate.Api.Families;

/// <summary>Creates a family.</summary>
/// <param name="Name">The family's name.</param>
/// <param name="Locale">Default language for its displays: <c>nb</c> or <c>en</c>.</param>
public sealed record CreateFamilyRequest(string Name, string? Locale);

/// <summary>Invites someone to a family.</summary>
/// <param name="Role">The role they get.</param>
/// <param name="Email">Optional address; the invitation is e-mailed when an e-mail server is configured.</param>
public sealed record InviteMemberRequest(FamilyRole Role, string? Email);

/// <summary>Changes a member's role.</summary>
/// <param name="Role">The new role.</param>
public sealed record ChangeRoleRequest(FamilyRole Role);

/// <summary>
/// Families for signed-in people: the families they belong to, members and invitations. Every check of membership
/// and role is in the handlers; another family's id answers 404.
/// </summary>
public static class FamilyEndpoints
{
    /// <summary>Maps <c>/api/families</c>.</summary>
    /// <param name="app">The route builder.</param>
    public static void MapFamilyEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/families").RequireAuthorization();
        group.MapGet("/", (ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
            d.Query<ListMyFamilies, IReadOnlyList<FamilySummary>>(new ListMyFamilies(user.UserId()), ct));
        group.MapPost("/", Create).RequireAuthorization(AuthClaims.FamilyAdminPolicy);
        group.MapGet("/{familyId:guid}", (Guid familyId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
            d.Query<GetFamily, FamilyDetails>(new GetFamily(familyId, user.UserId()), ct));
        group.MapDelete("/{familyId:guid}/members/{userId:guid}", async (Guid familyId, Guid userId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new RemoveMember(familyId, userId, user.UserId()), ct);
            return Results.NoContent();
        });
        group.MapPut("/{familyId:guid}/members/{userId:guid}/role", async (Guid familyId, Guid userId, ChangeRoleRequest r, ClaimsPrincipal user,
            IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new ChangeMemberRole(familyId, userId, r.Role, user.UserId()), ct);
            return Results.NoContent();
        });
        group.MapPost("/{familyId:guid}/invitations", Invite).RequireRateLimiting(Hosting.RateLimits.Auth);
        group.MapDelete("/{familyId:guid}/invitations/{invitationId:guid}", async (Guid invitationId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new RevokeInvitation(invitationId, user.UserId(), AsSiteAdmin: false), ct);
            return Results.NoContent();
        });
    }

    /// <summary>Creates a family with the caller as its first administrator; returns its id.</summary>
    private static async Task<IResult> Create(CreateFamilyRequest r, ClaimsPrincipal user, IDispatcher d, CancellationToken ct)
    {
        var id = Guid.CreateVersion7();
        await d.Send(new CreateFamily(id, r.Name ?? "", user.UserId(), r.Locale is "en" ? "en" : "nb"), ct);
        return Results.Created($"/api/families/{id}", new { id });
    }

    /// <summary>Creates a family invitation and returns its link (shown once); e-mails it when possible.</summary>
    private static async Task<IResult> Invite(Guid familyId, InviteMemberRequest r, ClaimsPrincipal user, IDispatcher d,
        UserManager<NestSlateUser> users, InvitationLinks links, IEmailSender email, CancellationToken ct)
    {
        var address = string.IsNullOrWhiteSpace(r.Email) ? null : r.Email.Trim();
        if (address is not null && !new EmailAddressAttribute().IsValid(address)) return ApiError.BadRequest("invitation.invalid_email");
        if (!Enum.IsDefined(r.Role)) return ApiError.BadRequest("invitation.invalid_role");

        var actor = user.UserId();
        var family = await d.Query<GetFamily, FamilyDetails>(new GetFamily(familyId, actor), ct); // 404 for outsiders
        var token = InvitationToken.New();
        var link = links.For(token);
        var sendMail = address is not null && await email.IsConfiguredAsync(ct);
        var inviter = await users.FindByIdAsync(actor.ToString());
        var mail = sendMail ? InvitationLinks.Email(InvitationPurpose.FamilyMember, inviter?.Locale ?? "nb",
            inviter?.DisplayName ?? "", family.Name, link) : null;

        var id = Guid.CreateVersion7();
        await d.Send(new CreateInvitation(id, InvitationPurpose.FamilyMember, familyId, r.Role, token, address, mail, actor), ct);
        return Results.Ok(new CreatedInvitation(id, link, DateTime.UtcNow + Invitation.Lifetime, sendMail));
    }
}
