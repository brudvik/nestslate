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

    TimeSpan DefaultRefresh { get; }

    Task<SourceResult> FetchAsync(SourceConfig config, CancellationToken ct);
}

public sealed record SourceConfig(Guid SourceConnectionId, Guid FamilyId, JsonElement Settings, string? Secret);

public sealed record SourceResult(JsonElement Data, DateTime FetchedAtUtc, DateTime ExpiresAtUtc);
