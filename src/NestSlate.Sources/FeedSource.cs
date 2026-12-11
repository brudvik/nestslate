using System.Text.Json;

namespace NestSlate.Sources;

/// <summary>Fetches a family's news feed for the worker and stores the headlines as the source's snapshot.</summary>
/// <param name="http">A client made with <see cref="SafeHttp.CreateHandler"/>: no private addresses.</param>
public sealed class FeedSource(HttpClient http)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>How often a feed is asked again.</summary>
    public static readonly TimeSpan Refresh = TimeSpan.FromMinutes(20);

    /// <summary>Fetches and reads a feed.</summary>
    /// <param name="url">The feed's address.</param>
    /// <param name="ct">Cancellation.</param>
    /// <returns>The snapshot: <c>{ title, items: [{ title, link, publishedUtc, summary }] }</c>.</returns>
    /// <exception cref="SourceException">The feed could not be fetched or read.</exception>
    public async Task<string> FetchAsync(string url, CancellationToken ct)
    {
        var (title, items) = FeedReader.Read(await SafeHttp.DownloadAsync(http, url, ct));
        return JsonSerializer.Serialize(new { title, items }, Json);
    }
}
