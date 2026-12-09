using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using NestSlate.Api.Auth;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Platform;
using NestSlate.Domain.Platform;
using NestSlate.Infrastructure.Email;
using NestSlate.Infrastructure.Identity;

namespace NestSlate.Api.Admin;

/// <summary>Saves the e-mail server settings from NestSlate Admin.</summary>
/// <param name="Host">SMTP host name.</param>
/// <param name="Port">SMTP port.</param>
/// <param name="Security">How the connection is secured.</param>
/// <param name="UserName">User name, or empty.</param>
/// <param name="Password">New password; <c>null</c> keeps the stored one, empty removes it.</param>
/// <param name="FromAddress">Sender address.</param>
/// <param name="FromName">Sender name.</param>
public sealed record EmailSettingsRequest(string Host, int Port, SmtpSecurity Security, string? UserName, string? Password,
    string FromAddress, string FromName);

/// <summary>
/// E-mail server settings in NestSlate Admin (site administrator with a passkey session only). E-mail is optional:
/// without it NestSlate runs with passkeys and in-app notifications only.
/// </summary>
public static class EmailAdminEndpoints
{
    /// <summary>Maps <c>/api/admin/email</c>.</summary>
    /// <param name="app">The route builder.</param>
    public static void MapEmailAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/email").RequireAuthorization(AuthClaims.SiteAdminPolicy);
        group.MapGet("/", async (IDispatcher dispatcher, CancellationToken ct) =>
            await dispatcher.Query<GetEmailSettings, EmailSettingsView?>(new GetEmailSettings(), ct) is { } view
                ? Results.Ok(view)
                : Results.NoContent());
        group.MapPut("/", Save);
        group.MapPost("/test", Test);
    }

    /// <summary>Validates and saves the settings through the <see cref="ConfigureEmail"/> command.</summary>
    private static async Task<IResult> Save(EmailSettingsRequest r, ClaimsPrincipal principal, UserManager<NestSlateUser> users,
        IDispatcher dispatcher, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(r.Host)) return ApiError.BadRequest("email.host_required");
        if (r.Port is < 1 or > 65535) return ApiError.BadRequest("email.port_invalid");
        if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(r.FromAddress)) return ApiError.BadRequest("email.from_invalid");
        if (string.IsNullOrWhiteSpace(r.FromName)) return ApiError.BadRequest("email.from_name_required");

        var adminId = Guid.Parse(users.GetUserId(principal)!);
        await dispatcher.Send(new ConfigureEmail(r.Host, r.Port, r.Security, r.UserName ?? "", r.Password, r.FromAddress, r.FromName, adminId), ct);
        return Results.NoContent();
    }

    /// <summary>Sends a test message to the administrator's own address, in the administrator's language.</summary>
    private static async Task<IResult> Test(ClaimsPrincipal principal, UserManager<NestSlateUser> users, IDispatcher dispatcher,
        ILogger<EmailSettingsRequest> log, CancellationToken ct)
    {
        var admin = await users.GetUserAsync(principal);
        if (admin?.Email is null) return Results.Unauthorized();
        try
        {
            await dispatcher.Send(new SendTestEmail(admin.Email, EmailTexts.Get(admin.Locale, "testEmail.subject"),
                EmailTexts.Get(admin.Locale, "testEmail.body")), ct);
            return Results.NoContent();
        }
        catch (EmailNotConfiguredException)
        {
            return ApiError.BadRequest("email.not_configured");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogWarning(ex, "Test e-mail failed.");
            return ApiError.BadRequest("email.test_failed");
        }
    }
}
