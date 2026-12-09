using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using NestSlate.Infrastructure.Identity;

namespace NestSlate.Api.Auth;

/// <summary>
/// Issues the session cookie after a successful sign-in, recording how the person signed in. Members get a
/// persistent, sliding session; the site administrator gets a browser session of at most eight hours.
/// </summary>
/// <param name="signIn">Identity's sign-in manager.</param>
/// <param name="users">The account store.</param>
/// <param name="time">The current time.</param>
public sealed class SessionIssuer(SignInManager<NestSlateUser> signIn, UserManager<NestSlateUser> users, TimeProvider time)
{
    /// <summary>Longest session for the site administrator.</summary>
    public static readonly TimeSpan SiteAdminSession = TimeSpan.FromHours(8);

    /// <summary>Signs the account in.</summary>
    /// <param name="user">The account that proved who it is.</param>
    /// <param name="method"><see cref="AuthClaims.Passkey"/> or <see cref="AuthClaims.EmailCode"/>.</param>
    public async Task SignInAsync(NestSlateUser user, string method)
    {
        var now = time.GetUtcNow();
        user.LastSignInAtUtc = now.UtcDateTime;
        await users.UpdateAsync(user);

        var siteAdmin = await users.IsInRoleAsync(user, PlatformRoles.SiteAdmin);
        var properties = siteAdmin
            ? new AuthenticationProperties { IsPersistent = false, ExpiresUtc = now + SiteAdminSession, AllowRefresh = false }
            : new AuthenticationProperties { IsPersistent = true };
        await signIn.SignInWithClaimsAsync(user, properties, [new Claim(AuthClaims.Method, method)]);
    }
}
