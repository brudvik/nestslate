using System.Net.Http.Json;
using System.Text.Json.Serialization;
using NestSlate.Infrastructure.Updates;

namespace NestSlate.Updater;

/// <summary>A release on GitHub with the files the updater needs.</summary>
/// <param name="Version">The release number, for example <c>1.4.0</c>.</param>
/// <param name="NotesUrl">Its page.</param>
/// <param name="PackageUrl">The package: <c>NestSlate.{version}.{date}.zip</c> (see <see cref="ReleaseAssets"/>).</param>
/// <param name="SignatureUrl">Its signature: the package's name with <c>.sig</c> added.</param>
public sealed record Release(string Version, string NotesUrl, string PackageUrl, string SignatureUrl);

/// <summary>
/// Reads the latest release of NestSlate's public repository through GitHub's REST API. No token: public releases need
/// none, and 60 calls an hour is far more than a check every few hours.
/// </summary>
/// <param name="http">A client for <c>api.github.com</c> and its downloads.</param>
/// <param name="options">The repository.</param>
public sealed class GitHubReleases(HttpClient http, UpdaterOptions options)
{
    /// <summary>The latest published release with a package and a signature.</summary>
    /// <param name="ct">Cancellation.</param>
    /// <returns>The release, or <c>null</c> when there is none yet.</returns>
    public async Task<Release?> LatestAsync(CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"https://api.github.com/repos/{options.Repository}/releases/latest");
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var response = await http.SendAsync(request, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<GitHubRelease>(ct);
        if (json is null || json.Draft || json.Prerelease || ReleaseVersion.Parse(json.TagName) is not { } version) return null;
        var package = json.Assets.FirstOrDefault(a => ReleaseAssets.IsPackage(a.Name, version.ToString()));
        var signature = package is null ? null : json.Assets.FirstOrDefault(a => a.Name == ReleaseAssets.SignatureOf(package.Name));
        return package is null || signature is null ? null
            : new Release(version.ToString(), json.HtmlUrl, package.BrowserDownloadUrl, signature.BrowserDownloadUrl);
    }

    /// <summary>Downloads a file.</summary>
    /// <param name="url">The address (a GitHub release asset).</param>
    /// <param name="path">Where to save it.</param>
    /// <param name="ct">Cancellation.</param>
    public async Task DownloadAsync(string url, string path, CancellationToken ct)
    {
        using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        await using var file = File.Create(path);
        await response.Content.CopyToAsync(file, ct);
    }

    private sealed record GitHubRelease(
        [property: JsonPropertyName("tag_name")] string TagName,
        [property: JsonPropertyName("html_url")] string HtmlUrl,
        [property: JsonPropertyName("draft")] bool Draft,
        [property: JsonPropertyName("prerelease")] bool Prerelease,
        [property: JsonPropertyName("assets")] List<GitHubAsset> Assets);

    private sealed record GitHubAsset(
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("browser_download_url")] string BrowserDownloadUrl);
}
