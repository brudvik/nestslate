using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using NestSlate.Application.Abstractions;
using NestSlate.Infrastructure.Identity;
using NestSlate.Infrastructure.Persistence;

namespace NestSlate.Api.Auth;

/// <summary>Session endpoints: what sign-in may offer, who is signed in, and signing out.</summary>
public static class SessionEndpoints
{
    /// <summary>Maps <c>/api/auth/options</c>, <c>/api/auth/me</c> and <c>/api/auth/sign-out</c>.</summary>
    /// <param name="app">The route builder.</param>
    public static void MapSessionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth");
        group.MapGet("/options", Options);
        group.MapGet("/me", Me).RequireAuthorization();
        group.MapPost("/sign-out", async (SignInManager<NestSlateUser> signIn) =>
        {
            await signIn.SignOutAsync();
            return Results.NoContent();
        });
    }

    /// <summary>
    /// Tells the sign-in page whether setup is open and whether e-mail codes can be offered. Before a database is
    /// configured, setup is open and nothing else is resolved (the account store needs the database).
    /// </summary>
    private static async Task<IResult> Options(DatabaseConnection connection, IServiceProvider services, CancellationToken ct)
    {
        if (!connection.HasSettings) return Results.Ok(new AuthOptionsResponse(true, false));
        var users = services.GetRequiredService<UserManager<NestSlateUser>>();
        var email = services.GetRequiredService<IEmailSender>();
        return Results.Ok(new AuthOptionsResponse(await SetupState.IsOpenAsync(users, ct), await email.IsConfiguredAsync(ct)));
    }

    /// <summary>Returns the signed-in account.</summary>
    private static async Task<IResult> Me(ClaimsPrincipal principal, UserManager<NestSlateUser> users)
    {
        if (await users.GetUserAsync(principal) is not { } user) return Results.Unauthorized();
        return Results.Ok(new MeResponse(
            user.Id,
            user.Email ?? "",
            user.DisplayName,
            user.Locale,
            [.. await users.GetRolesAsync(user)],
            principal.FindFirstValue(AuthClaims.Method),
            (await users.GetPasskeysAsync(user)).Count));
    }
}
