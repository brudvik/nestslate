using NestSlate.Domain.Common;

namespace NestSlate.Application.SmartHome;

/// <summary>Checks the API client and callback for an Athom sign-in.</summary>
internal static class HomeyLoginInput
{
    /// <summary>The longest client id or secret accepted.</summary>
    public const int MaxLength = 200;

    /// <summary>Refuses an empty or overlong client id, or a callback that is not an absolute http(s) address.</summary>
    /// <param name="clientId">The API client.</param>
    /// <param name="redirectUri">The callback.</param>
    /// <exception cref="DomainException"><c>smarthome.invalid_client</c> or <c>smarthome.invalid_url</c>.</exception>
    public static void Check(string clientId, string redirectUri)
    {
        if (string.IsNullOrWhiteSpace(clientId) || clientId.Length > MaxLength) throw new DomainException("smarthome.invalid_client");
        if (!Uri.TryCreate(redirectUri, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") || redirectUri.Length > 300)
            throw new DomainException("smarthome.invalid_url");
    }
}
