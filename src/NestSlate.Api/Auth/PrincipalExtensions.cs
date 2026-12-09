using System.Security.Claims;

namespace NestSlate.Api.Auth;

/// <summary>Reads the signed-in account from the session cookie's claims.</summary>
public static class PrincipalExtensions
{
    /// <summary>The account id of the signed-in person.</summary>
    /// <param name="principal">The request's user.</param>
    /// <returns>The account id.</returns>
    /// <exception cref="InvalidOperationException">Nobody is signed in (endpoints using this require authorization).</exception>
    public static Guid UserId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : throw new InvalidOperationException("No signed-in user on an endpoint that requires one.");
}
