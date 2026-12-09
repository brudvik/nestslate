using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using NestSlate.Api.Auth;
using NestSlate.Api.Hosting;
using NestSlate.Infrastructure.Identity;
using NestSlate.Infrastructure.Persistence;

namespace NestSlate.Api.Setup;

/// <summary>Starts first-run setup: the setup code from the server log and who the site administrator will be.</summary>
/// <param name="Code">The setup code from the server, when <c>GET /api/setup</c> says it is required; otherwise empty.</param>
/// <param name="Email">The site administrator's e-mail address (used as the account name).</param>
/// <param name="DisplayName">The site administrator's name.</param>
public sealed record SetupStartRequest(string Code, string Email, string DisplayName);

/// <summary>Completes first-run setup with the passkey the browser just created.</summary>
/// <param name="Code">The setup code again, so the second step cannot be called alone.</param>
/// <param name="Credential">The new passkey (<c>PublicKeyCredential.toJSON()</c>).</param>
/// <param name="Locale">The language the administrator chose in the browser: <c>nb</c> or <c>en</c>.</param>
public sealed record SetupCompleteRequest(string Code, System.Text.Json.JsonElement Credential, string? Locale);

/// <summary>
/// First-run setup in the browser. While no site administrator exists, one can be created with a passkey (required).
/// From the local network during the first hour no code is needed; otherwise the setup code is (see
/// <see cref="SetupAccess"/>). Then setup closes for good; <c>reset.ps1</c> reopens it.
/// </summary>
public static class SetupEndpoints
{
    /// <summary>Maps <c>/api/setup</c>.</summary>
    /// <param name="app">The route builder.</param>
    public static void MapSetupEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/setup").RequireRateLimiting(RateLimits.Auth);
        group.MapGet("/", Status);
        group.MapPost("/passkey/options", Start);
        group.MapPost("/complete", Complete);
    }

    /// <summary>Whether setup is open, whether this browser must give the code, and where the code is on the server.</summary>
    /// <remarks>The step is <c>database</c> until a database is configured, then <c>admin</c>.</remarks>
    private static async Task<IResult> Status(HttpContext http, SetupState setup, DatabaseConnection connection, IServiceProvider services,
        IOptions<SetupOptions> options, SetupCodeFile codeFile, TimeProvider time)
    {
        var step = connection.HasSettings ? "admin" : "database";
        var open = step == "database" || await SetupState.IsOpenAsync(services.GetRequiredService<UserManager<NestSlateUser>>());
        var codeRequired = !open || CodeRequired(http, setup, options.Value, time);
        return Results.Ok(new { open, step = open ? step : null, codeRequired, codeFile = open && codeRequired ? codeFile.DisplayPath : null });
    }

    /// <summary>Checks the setup code (when required) and returns WebAuthn creation options for the new site administrator.</summary>
    private static async Task<IResult> Start(SetupStartRequest request, HttpContext http, SetupState setup, UserManager<NestSlateUser> users,
        SignInManager<NestSlateUser> signIn, IOptions<SetupOptions> options, TimeProvider time)
    {
        if (await Guard(request.Code, http, setup, users, options.Value, time) is { } refused) return refused;
        var email = request.Email?.Trim() ?? "";
        if (!new EmailAddressAttribute().IsValid(email)) return ApiError.BadRequest("setup.invalid_email");
        if (string.IsNullOrWhiteSpace(request.DisplayName)) return ApiError.BadRequest("setup.name_required");
        if (await users.FindByEmailAsync(email) is not null) return ApiError.BadRequest("setup.email_taken");

        // The user entity is kept by Identity with the ceremony state, so the second step cannot swap it.
        var entity = new PasskeyUserEntity { Id = Guid.CreateVersion7().ToString(), Name = email, DisplayName = request.DisplayName.Trim() };
        return Results.Content(await signIn.MakePasskeyCreationOptionsAsync(entity), "application/json");
    }

    /// <summary>Verifies the new passkey, creates the site administrator, stores the passkey and signs in.</summary>
    private static async Task<IResult> Complete(SetupCompleteRequest request, HttpContext http, SetupState setup,
        UserManager<NestSlateUser> users, SignInManager<NestSlateUser> signIn, SessionIssuer sessions, TimeProvider time,
        IOptions<SetupOptions> options, SetupCodeFile codeFile, ILogger<SetupState> log)
    {
        if (await Guard(request.Code, http, setup, users, options.Value, time) is { } refused) return refused;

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

        codeFile.Delete();
        log.LogWarning("First-run setup completed: site administrator {AdminId} created. Setup is now closed.", admin.Id);
        await sessions.SignInAsync(admin, AuthClaims.Passkey);
        return Results.NoContent();
    }

    /// <summary>Refuses when setup is closed (404, so a finished site does not advertise it) or a required code is wrong.</summary>
    private static async Task<IResult?> Guard(string? code, HttpContext http, SetupState setup, UserManager<NestSlateUser> users,
        SetupOptions options, TimeProvider time)
    {
        if (!await SetupState.IsOpenAsync(users)) return Results.NotFound();
        if (!CodeRequired(http, setup, options, time)) return null;
        return setup.Matches(code) ? null : ApiError.BadRequest("setup.invalid_code");
    }

    /// <summary>Applies <see cref="SetupAccess.CodeRequired"/> to this request.</summary>
    /// <param name="http">The request.</param>
    /// <param name="setup">The setup state with the start time.</param>
    /// <param name="options">The setup settings.</param>
    /// <param name="time">The clock.</param>
    /// <returns><c>true</c> when the setup code must be given.</returns>
    internal static bool CodeRequired(HttpContext http, SetupState setup, SetupOptions options, TimeProvider time) =>
        SetupAccess.CodeRequired(options, setup.StartedAtUtc, time.GetUtcNow().UtcDateTime,
            http.Connection.RemoteIpAddress, ReverseProxy.HasUntrustedForwarding(http.Request));
}
