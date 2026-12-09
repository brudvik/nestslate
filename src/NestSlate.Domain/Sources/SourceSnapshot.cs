namespace NestSlate.Domain.Sources;

/// <summary>
/// The latest data fetched for one key (<c>weather:59.41,10.48</c> or <c>source:{id}</c>), shared by every board that
/// uses it: twenty screens with the same weather make one call. A failed fetch keeps the last good data and records
/// the error, so screens keep showing something.
/// </summary>
public sealed class SourceSnapshot
{
    /// <summary>For EF Core materialisation only.</summary>
    private SourceSnapshot() { }

    /// <summary>Creates an empty snapshot for a key.</summary>
    /// <param name="key">The key.</param>
    public SourceSnapshot(string key) => Key = key;

    /// <summary>What the data is for.</summary>
    public string Key { get; private set; } = "";

    /// <summary>The normalised data as JSON, or <c>null</c> before the first successful fetch.</summary>
    public string? Data { get; private set; }

    /// <summary>When the data was fetched, in UTC.</summary>
    public DateTime? FetchedAtUtc { get; private set; }

    /// <summary>When to fetch again, in UTC.</summary>
    public DateTime NextFetchAtUtc { get; private set; }

    /// <summary>Error code of the last attempt, or <c>null</c> when it succeeded.</summary>
    public string? Error { get; private set; }

    /// <summary>Stores new data.</summary>
    /// <param name="data">The data as JSON.</param>
    /// <param name="fetchedAtUtc">When it was fetched.</param>
    /// <param name="nextFetchAtUtc">When to fetch again.</param>
    public void Store(string data, DateTime fetchedAtUtc, DateTime nextFetchAtUtc)
    {
        Data = data;
        FetchedAtUtc = fetchedAtUtc;
        NextFetchAtUtc = nextFetchAtUtc;
        Error = null;
    }

    /// <summary>Records a failed attempt; the last good data stays.</summary>
    /// <param name="error">An error code, for example <c>source.unreachable</c>.</param>
    /// <param name="retryAtUtc">When to try again.</param>
    public void Fail(string error, DateTime retryAtUtc)
    {
        Error = error.Length > 60 ? error[..60] : error;
        NextFetchAtUtc = retryAtUtc;
    }
}
