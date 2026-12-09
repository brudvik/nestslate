using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using NestSlate.Api.Auth;
using NestSlate.Api.Hosting;
using NestSlate.Infrastructure.Identity;

namespace NestSlate.Api.Setup;

/// <summary>Starts first-run setup: the setup code from the server log and who the site administrator will be.</summary>
/// <param name="Code">The setup code written to the server log at start-up.</param>
/// <param name="Email">The site administrator's e-mail address (used as the account name).</param>
/// <param name="DisplayName">The site administrator's name.</param>
public sealed record SetupStartRequest(string Code, string Email, string DisplayName);

/// <summary>Completes first-run setup with the passkey the browser just created.</summary>
/// <param name="Code">The setup code again, so the second step cannot be called alone.</param>
/// <param name="Credential">The new passkey (<c>PublicKeyCredential.toJSON()</c>).</param>
/// <param name="Locale">The language the administrator chose in the browser: <c>nb</c> or <c>en</c>.</param>
public sealed record SetupCompleteRequest(string Code, System.Text.Json.JsonElement Credential, string? Locale);

/// <summary>
/// First-run setup in the browser. While no site administrator exists, a person with the setup code creates one,
/// with a passkey (required). Then setup closes for good; <c>reset.ps1</c> reopens it.
/// </summary>
public static class SetupEndpoints
{
    /// <summary>Maps <c>/api/setup</c>.</summary>
    /// <param name="app">The route builder.</param>
    public static void MapSetupEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/setup").RequireRateLimiting(RateLimits.Auth);
        group.MapGet("/", async (UserManager<NestSlateUser> users) => Results.Ok(new { open = await SetupState.IsOpenAsync(users) }));
        group.MapPost("/passkey/options", Start);
        group.MapPost("/complete", Complete);
    }

    /// <summary>Checks the setup code and returns WebAuthn creation options for the new site administrator.</summary>
    private static async Task<IResult> Start(SetupStartRequest request, SetupState setup, UserManager<NestSlateUser> users,
        SignInManager<NestSlateUser> signIn)
    {
        if (await Guard(request.Code, setup, users) is { } refused) return refused;
        var email = request.Email?.Trim() ?? "";
        if (!new EmailAddressAttribute().IsValid(email)) return ApiError.BadRequest("setup.invalid_email");
        if (string.IsNullOrWhiteSpace(request.DisplayName)) return ApiError.BadRequest("setup.name_required");
        if (await users.FindByEmailAsync(email) is not null) return ApiError.BadRequest("setup.email_taken");

        // The user entity is kept by Identity with the ceremony state, so the second step cannot swap it.
        var entity = new PasskeyUserEntity { Id = Guid.CreateVersion7().ToString(), Name = email, DisplayName = request.DisplayName.Trim() };
        return Results.Content(await signIn.MakePasskeyCreationOptionsAsync(entity), "application/json");
    }

    /// <summary>Verifies the new passkey, creates the site administrator, stores the passkey and signs in.</summary>
    private static async Task<IResult> Complete(SetupCompleteRequest request, SetupState setup, UserManager<NestSlateUser> users,
        SignInManager<NestSlateUser> signIn, SessionIssuer sessions, TimeProvider time, ILogger<SetupState> log)
    {
        if (await Guard(request.Code, setup, users) is { } refused) return refused;

        var attestation = await signIn.PerformPasskeyAttestationAsync(request.Credential.GetRawText());
        if (!attestation.Succeeded) return ApiError.BadRequest("setup.passkey_failed");

        var entity = attestation.UserEntity;
        var admin = new NestSlateUser
        {
            Id = Guid.Parse(entity.Id),
            UserName = entity.Name,
            Email = entity.Name,
            DisplayName = entity.DisplayName,
            Locale = request.Locale is "en" ? "en" : "nb",
            CreatedAtUtc = time.GetUtcNow().UtcDateTime,
        };
        var created = await users.CreateAsync(admin);
        if (!created.Succeeded) return ApiError.BadRequest("setup.email_taken");
        await users.AddToRoleAsync(admin, PlatformRoles.SiteAdmin);
        attestation.Passkey.Name = "Setup";
        await users.AddOrUpdatePasskeyAsync(admin, attestation.Passkey);

        log.LogWarning("First-run setup completed: site administrator {AdminId} created. Setup is now closed.", admin.Id);
        await sessions.SignInAsync(admin, AuthClaims.Passkey);
        return Results.NoContent();
    }

    /// <summary>Refuses when setup is closed (404, so a finished site does not advertise it) or the code is wrong.</summary>
    private static async Task<IResult?> Guard(string? code, SetupState setup, UserManager<NestSlateUser> users)
    {
        if (!await SetupState.IsOpenAsync(users)) return Results.NotFound();
        return setup.Matches(code) ? null : ApiError.BadRequest("setup.invalid_code");
    }
}
