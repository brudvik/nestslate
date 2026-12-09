using NestSlate.Domain.Common;

namespace NestSlate.Application.Sources;

/// <summary>
/// Checks an ICS link typed by a family administrator: http or https (<c>webcal://</c> is read as https), absolute,
/// at most 2000 characters. Where it may point is checked again when it is fetched (the fetcher refuses this
/// machine and link-local addresses).
/// </summary>
public static class SourceLink
{
    /// <summary>The link to store and fetch.</summary>
    /// <param name="link">What was typed.</param>
    /// <returns>The normalised link.</returns>
    /// <exception cref="DomainException"><c>source.invalid_url</c>.</exception>
    public static Uri Normalize(string? link)
    {
        var text = (link ?? "").Trim();
        if (text.StartsWith("webcal://", StringComparison.OrdinalIgnoreCase)) text = "https://" + text["webcal://".Length..];
        return text.Length <= 2000 && Uri.TryCreate(text, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"
            && !string.IsNullOrEmpty(uri.Host) && string.IsNullOrEmpty(uri.UserInfo)
            ? uri
            : throw new DomainException("source.invalid_url");
    }
}
