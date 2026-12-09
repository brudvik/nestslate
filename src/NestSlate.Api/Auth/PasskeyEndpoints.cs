using Microsoft.AspNetCore.Identity;
using NestSlate.Api.Hosting;
using NestSlate.Infrastructure.Identity;

namespace NestSlate.Api.Auth;

/// <summary>Sign-in with a passkey (WebAuthn). Discoverable credentials: the person does not type an e-mail address.</summary>
public static class PasskeyEndpoints
{
    /// <summary>Maps <c>/api/auth/passkey</c>.</summary>
    /// <param name="app">The route builder.</param>
    public static void MapPasskeyEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth/passkey").RequireRateLimiting(RateLimits.Auth);
        group.MapPost("/options", async (SignInManager<NestSlateUser> signIn) =>
            Results.Content(await signIn.MakePasskeyRequestOptionsAsync(null), "application/json"));
        group.MapPost("/", SignIn);
    }

    /// <summary>Verifies the assertion, stores the passkey's new signature counter and signs in.</summary>
    private static async Task<IResult> SignIn(CredentialRequest request, SignInManager<NestSlateUser> signIn,
        UserManager<NestSlateUser> users, SessionIssuer sessions)
    {
        var assertion = await signIn.PerformPasskeyAssertionAsync(request.Credential.GetRawText());
        if (!assertion.Succeeded) return ApiError.BadRequest("auth.passkey_failed");
        if (await users.IsLockedOutAsync(assertion.User)) return ApiError.BadRequest("auth.locked_out");

        await users.AddOrUpdatePasskeyAsync(assertion.User, assertion.Passkey);
        await sessions.SignInAsync(assertion.User, AuthClaims.Passkey);
        return Results.NoContent();
    }
}
