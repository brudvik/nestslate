using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using NestSlate.Application.Abstractions;
using NestSlate.Infrastructure.Identity;

namespace NestSlate.Api.Auth;

/// <summary>
/// The signed-in account's own passkeys: list, add and remove. The last passkey cannot be removed when it is the only
/// way in: always for the site administrator, and for everyone when no e-mail server is configured.
/// </summary>
public static class AccountPasskeyEndpoints
{
    /// <summary>Maps <c>/api/account/passkeys</c>.</summary>
    /// <param name="app">The route builder.</param>
    public static void MapAccountPasskeyEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/account/passkeys").RequireAuthorization();
        group.MapGet("/", List);
        group.MapPost("/options", Options);
        group.MapPost("/", Add);
        group.MapDelete("/{id}", Remove);
    }

    private static async Task<IResult> List(ClaimsPrincipal principal, UserManager<NestSlateUser> users)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null) return Results.Unauthorized();
        return Results.Ok((await users.GetPasskeysAsync(user))
            .Select(p => new PasskeyResponse(WebEncoders.Base64UrlEncode(p.CredentialId), p.Name, p.CreatedAt)));
    }

    /// <summary>WebAuthn creation options for a new passkey on the current account.</summary>
    private static async Task<IResult> Options(ClaimsPrincipal principal, UserManager<NestSlateUser> users, SignInManager<NestSlateUser> signIn)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null) return Results.Unauthorized();
        var entity = new PasskeyUserEntity { Id = user.Id.ToString(), Name = user.Email!, DisplayName = user.DisplayName };
        return Results.Content(await signIn.MakePasskeyCreationOptionsAsync(entity), "application/json");
    }

    /// <summary>Verifies and stores a new passkey for the current account.</summary>
    private static async Task<IResult> Add(CredentialRequest request, ClaimsPrincipal principal, UserManager<NestSlateUser> users,
        SignInManager<NestSlateUser> signIn)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null) return Results.Unauthorized();
        var attestation = await signIn.PerformPasskeyAttestationAsync(request.Credential.GetRawText());
        if (!attestation.Succeeded || attestation.UserEntity.Id != user.Id.ToString()) return ApiError.BadRequest("passkey.registration_failed");

        var name = request.Name?.Trim();
        attestation.Passkey.Name = string.IsNullOrEmpty(name) ? null : name[..Math.Min(100, name.Length)];
        var added = await users.AddOrUpdatePasskeyAsync(user, attestation.Passkey);
        if (!added.Succeeded) return ApiError.BadRequest("passkey.registration_failed");
        var p = attestation.Passkey;
        return Results.Ok(new PasskeyResponse(WebEncoders.Base64UrlEncode(p.CredentialId), p.Name, p.CreatedAt));
    }

    /// <summary>Removes a passkey, unless it is the last way into the account.</summary>
    private static async Task<IResult> Remove(string id, ClaimsPrincipal principal, UserManager<NestSlateUser> users,
        IEmailSender email, CancellationToken ct)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null) return Results.Unauthorized();
        byte[] credentialId;
        try { credentialId = WebEncoders.Base64UrlDecode(id); }
        catch (FormatException) { return Results.NotFound(); }

        var passkeys = await users.GetPasskeysAsync(user);
        if (!passkeys.Any(p => p.CredentialId.AsSpan().SequenceEqual(credentialId))) return Results.NotFound();
        var onlyWayIn = await users.IsInRoleAsync(user, PlatformRoles.SiteAdmin) || !await email.IsConfiguredAsync(ct);
        if (passkeys.Count == 1 && onlyWayIn) return ApiError.BadRequest("passkey.last_one");

        await users.RemovePasskeyAsync(user, credentialId);
        return Results.NoContent();
    }
}
