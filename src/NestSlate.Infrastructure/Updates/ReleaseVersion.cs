namespace NestSlate.Infrastructure.Updates;

/// <summary>
/// A release number such as <c>1.4.2</c> (a leading <c>v</c> from a Git tag is allowed). Pre-release and build suffixes
/// are ignored for ordering: NestSlate releases are plain numbers, and a development build (<c>0.0.0</c>) is older than
/// every release, so it is always offered the latest.
/// </summary>
public static class ReleaseVersion
{
    /// <summary>Reads a release number.</summary>
    /// <param name="text">For example <c>v1.4.2</c> or <c>1.4.2+abc</c>.</param>
    /// <returns>The number, or <c>null</c> when it is not one.</returns>
    public static Version? Parse(string? text)
    {
        var plain = (text ?? "").Trim().TrimStart('v', 'V').Split('+', '-')[0];
        return Version.TryParse(plain, out var v) && v.Major >= 0 ? new Version(v.Major, Math.Max(0, v.Minor), Math.Max(0, v.Build)) : null;
    }

    /// <summary>Whether <paramref name="candidate"/> is newer than <paramref name="current"/>.</summary>
    /// <param name="candidate">The offered release.</param>
    /// <param name="current">The installed release.</param>
    /// <returns><c>true</c> when the candidate is a valid, newer release.</returns>
    public static bool IsNewer(string? candidate, string? current) =>
        Parse(candidate) is { } c && c > (Parse(current) ?? new Version(0, 0, 0));
}
