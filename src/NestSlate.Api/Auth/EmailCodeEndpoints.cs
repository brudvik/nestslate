using System.Globalization;
using Microsoft.AspNetCore.Identity;
using NestSlate.Api.Hosting;
using NestSlate.Application.Abstractions;
using NestSlate.Infrastructure.Email;
using NestSlate.Infrastructure.Identity;

namespace NestSlate.Api.Auth;

/// <summary>
/// Sign-in with a one-time e-mail code. Only offered when an e-mail server is configured; the site administrator
/// can never use it (passkey only). Responses never reveal whether an address has an account.
/// </summary>
public static class EmailCodeEndpoints
{
    /// <summary>Maps <c>/api/auth/email-code</c>.</summary>
    /// <param name="app">The route builder.</param>
    public static void MapEmailCodeEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth/email-code").RequireRateLimiting(RateLimits.Auth);
        group.MapPost("/", Request);
        group.MapPost("/verify", Verify);
    }

    /// <summary>Sends a code if the address belongs to an account that may use codes. Always answers 202.</summary>
    private static async Task<IResult> Request(EmailCodeRequest request, UserManager<NestSlateUser> users, IEmailSender email,
        TimeProvider time, ILogger<EmailCodeRequest> log, CancellationToken ct)
    {
        if (!await email.IsConfiguredAsync(ct)) return ApiError.BadRequest("auth.email_unavailable");

        var user = await users.FindByEmailAsync(request.Email?.Trim() ?? "");
        if (user is null || await users.IsLockedOutAsync(user) || await users.IsInRoleAsync(user, PlatformRoles.SiteAdmin))
        {
            return Results.Accepted();
        }

        var code = SignInCodes.Issue(user, time.GetUtcNow().UtcDateTime);
        await users.UpdateAsync(user);
        var values = new Dictionary<string, string>
        {
            ["code"] = code,
            ["name"] = user.DisplayName,
            ["minutes"] = SignInCodes.Lifetime.TotalMinutes.ToString(CultureInfo.InvariantCulture),
        };
        try
        {
            await email.SendAsync(new EmailMessage(user.Email!, EmailTexts.Get(user.Locale, "signInCode.subject", values),
                EmailTexts.Get(user.Locale, "signInCode.body", values)), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "Could not send a sign-in code to account {UserId}.", user.Id); // never log the address
        }
        return Results.Accepted();
    }

    /// <summary>Signs in when the code is right. Wrong codes count towards the account lockout.</summary>
    private static async Task<IResult> Verify(EmailCodeVerifyRequest request, UserManager<NestSlateUser> users,
        SessionIssuer sessions, TimeProvider time)
    {
        var user = await users.FindByEmailAsync(request.Email?.Trim() ?? "");
        if (user is null || await users.IsInRoleAsync(user, PlatformRoles.SiteAdmin)) return ApiError.BadRequest("auth.invalid_code");
        if (await users.IsLockedOutAsync(user)) return ApiError.BadRequest("auth.locked_out");

        if (!SignInCodes.Verify(user, request.Code ?? "", time.GetUtcNow().UtcDateTime))
        {
            await users.UpdateAsync(user);
            await users.AccessFailedAsync(user);
            return ApiError.BadRequest("auth.invalid_code");
        }

        user.EmailConfirmed = true; // receiving the code proves the address
        await users.ResetAccessFailedCountAsync(user);
        await sessions.SignInAsync(user, AuthClaims.EmailCode);
        return Results.NoContent();
    }
}
