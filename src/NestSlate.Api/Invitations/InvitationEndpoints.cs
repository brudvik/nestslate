using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using NestSlate.Api.Auth;
using NestSlate.Api.Hosting;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Invitations;
using NestSlate.Domain.Invitations;
using NestSlate.Infrastructure.Identity;
using NestSlate.Infrastructure.Persistence;

namespace NestSlate.Api.Invitations;

/// <summary>Starts accepting an invitation with a new account.</summary>
/// <param name="Email">The new account's e-mail address (its account name).</param>
/// <param name="DisplayName">The new account's name.</param>
public sealed record InvitationAccountRequest(string Email, string DisplayName);

/// <summary>Completes accepting an invitation with the passkey the browser just created.</summary>
/// <param name="Credential">The new passkey (<c>PublicKeyCredential.toJSON()</c>).</param>
/// <param name="Locale">The language chosen in the browser.</param>
public sealed record InvitationAcceptRequest(System.Text.Json.JsonElement Credential, string? Locale);

/// <summary>
/// Accepting invitations. Protocol code like setup and sign-in: the account and passkey are made with Identity here,
/// and the invitation is used through <see cref="AcceptInvitation"/> in the same database transaction, so a failure
/// never leaves an account without its membership (or the other way round).
/// </summary>
public static class InvitationEndpoints
{
    /// <summary>Maps <c>/api/invitations/{token}</c>.</summary>
    /// <param name="app">The route builder.</param>
    public static void MapInvitationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/invitations/{token}").RequireRateLimiting(RateLimits.Auth);
        group.MapGet("/", async (string token, IDispatcher d, CancellationToken ct) =>
            await d.Query<GetInvitation, InvitationPreview?>(new GetInvitation(token), ct) is { } preview
                ? Results.Ok(preview)
                : ApiError.NotFound("invitation.not_found"));
        group.MapPost("/passkey/options", Options);
        group.MapPost("/accept", AcceptWithNewAccount);
        group.MapPost("/join", Join).RequireAuthorization();
    }

    /// <summary>Checks the invitation and the new account's details, and returns WebAuthn creation options.</summary>
    private static async Task<IResult> Options(string token, InvitationAccountRequest r, IDispatcher d, UserManager<NestSlateUser> users,
        SignInManager<NestSlateUser> signIn, CancellationToken ct)
    {
        if (await Usable(token, d, ct) is { } refused) return refused;
        var email = r.Email?.Trim() ?? "";
        if (!new EmailAddressAttribute().IsValid(email)) return ApiError.BadRequest("invitation.invalid_email");
        if (string.IsNullOrWhiteSpace(r.DisplayName)) return ApiError.BadRequest("invitation.name_required");
        if (await users.FindByEmailAsync(email) is not null) return ApiError.BadRequest("invitation.email_taken");

        var entity = new PasskeyUserEntity { Id = Guid.CreateVersion7().ToString(), Name = email, DisplayName = r.DisplayName.Trim() };
        return Results.Content(await signIn.MakePasskeyCreationOptionsAsync(entity), "application/json");
    }

    /// <summary>Creates the account with its passkey, uses the invitation, and signs in, all or nothing.</summary>
    private static async Task<IResult> AcceptWithNewAccount(string token, InvitationAcceptRequest r, IDispatcher d, NestSlateDbContext db,
        UserManager<NestSlateUser> users, SignInManager<NestSlateUser> signIn, SessionIssuer sessions, TimeProvider time, CancellationToken ct)
    {
        if (await Usable(token, d, ct) is { } refused) return refused;
        var preview = (await d.Query<GetInvitation, InvitationPreview?>(new GetInvitation(token), ct))!;
        var attestation = await signIn.PerformPasskeyAttestationAsync(r.Credential.GetRawText());
        if (!attestation.Succeeded) return ApiError.BadRequest("passkey.registration_failed");

        var entity = attestation.UserEntity;
        var account = new NestSlateUser
        {
            Id = Guid.Parse(entity.Id),
            UserName = entity.Name,
            Email = entity.Name,
            // An e-mailed invitation proves the address only when it is the one the invitation was sent to.
            EmailConfirmed = string.Equals(preview.Email, entity.Name, StringComparison.OrdinalIgnoreCase),
            DisplayName = entity.DisplayName,
            Locale = r.Locale is "en" ? "en" : "nb",
            CreatedAtUtc = time.GetUtcNow().UtcDateTime,
        };

        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            if (!(await users.CreateAsync(account)).Succeeded) return ApiError.BadRequest("invitation.email_taken");
            attestation.Passkey.Name = "NestSlate";
            await users.AddOrUpdatePasskeyAsync(account, attestation.Passkey);
            await d.Send(new AcceptInvitation(token, account.Id), ct);
            if (preview.Purpose == InvitationPurpose.FamilyAdministrator) await users.AddToRoleAsync(account, PlatformRoles.FamilyAdmin);
            await tx.CommitAsync(ct);
        }
        await sessions.SignInAsync(account, AuthClaims.Passkey);
        return Results.NoContent();
    }

    /// <summary>Uses the invitation for the signed-in account (someone who already has NestSlate).</summary>
    private static async Task<IResult> Join(string token, ClaimsPrincipal user, IDispatcher d, NestSlateDbContext db,
        UserManager<NestSlateUser> users, SignInManager<NestSlateUser> signIn, CancellationToken ct)
    {
        if (await Usable(token, d, ct) is { } refused) return refused;
        var preview = (await d.Query<GetInvitation, InvitationPreview?>(new GetInvitation(token), ct))!;
        if (await users.FindByIdAsync(user.UserId().ToString()) is not { } account) return Results.Unauthorized();
        if (await users.IsInRoleAsync(account, PlatformRoles.SiteAdmin)) return ApiError.BadRequest("invitation.site_admin");

        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            await d.Send(new AcceptInvitation(token, account.Id), ct);
            if (preview.Purpose == InvitationPurpose.FamilyAdministrator && !await users.IsInRoleAsync(account, PlatformRoles.FamilyAdmin))
            {
                await users.AddToRoleAsync(account, PlatformRoles.FamilyAdmin);
            }
            await tx.CommitAsync(ct);
        }
        await signIn.RefreshSignInAsync(account); // new roles in the cookie; keeps how the session signed in
        return Results.NoContent();
    }

    /// <summary>404 for an unknown token, 400 with the reason when it is revoked, used or expired; otherwise <c>null</c>.</summary>
    private static async Task<IResult?> Usable(string token, IDispatcher d, CancellationToken ct) =>
        await d.Query<GetInvitation, InvitationPreview?>(new GetInvitation(token), ct) switch
        {
            null => ApiError.NotFound("invitation.not_found"),
            { Problem: { } problem } => ApiError.BadRequest(problem),
            _ => null,
        };
}
