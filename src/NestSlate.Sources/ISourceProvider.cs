using System.Text.Json;

namespace NestSlate.Sources;

/// <summary>
/// A data source (Yr, ICS, Entur, power prices ...). Sources are always fetched on the server, cached and pushed
/// to displays; a display never calls a source itself.
/// </summary>
public interface ISourceProvider
{
    /// <summary>Stable key stored on SourceConnection, e.g. "yr", "ics", "entur".</summary>
    string Key { get; }

    /// <summary>JSON Schema for the settings; NestSlate Studio builds its settings form from it.</summary>
    JsonDocument ConfigSchema { get; }

    /// <summary>How often the source is fetched unless the settings or the source's own cache headers say otherwise.</summary>
    TimeSpan DefaultRefresh { get; }

    /// <summary>Fetches and normalises the source's data for one configured connection.</summary>
    /// <param name="config">The family's settings for this source, with the decrypted secret if it has one.</param>
    /// <param name="ct">Cancels the fetch.</param>
    /// <returns>The normalised data and how long it may be cached.</returns>
    Task<SourceResult> FetchAsync(SourceConfig config, CancellationToken ct);
}

/// <summary>A family's configured connection to a source, as handed to <see cref="ISourceProvider.FetchAsync"/>.</summary>
/// <param name="SourceConnectionId">The configured connection.</param>
/// <param name="FamilyId">The family that owns the connection.</param>
/// <param name="Settings">Settings validated against <see cref="ISourceProvider.ConfigSchema"/>.</param>
/// <param name="Secret">Decrypted API key, token or private URL, if the source needs one.</param>
public sealed record SourceConfig(Guid SourceConnectionId, Guid FamilyId, JsonElement Settings, string? Secret);

/// <summary>Normalised data from a source, stored as a snapshot and pushed to displays.</summary>
/// <param name="Data">The data in the shape the matching widget expects.</param>
/// <param name="FetchedAtUtc">When the data was fetched, in UTC.</param>
/// <param name="ExpiresAtUtc">When the data should be fetched again, in UTC.</param>
public sealed record SourceResult(JsonElement Data, DateTime FetchedAtUtc, DateTime ExpiresAtUtc);
