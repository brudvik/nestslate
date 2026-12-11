namespace NestSlate.Sources;

/// <summary>Error codes a fetch can end with. They reach Studio and displays as translation keys (<c>errors.*</c>).</summary>
public static class SourceErrors
{
    /// <summary>No answer, or a server error.</summary>
    public const string Unreachable = "source.unreachable";

    /// <summary>The link answered 404 or 410.</summary>
    public const string NotFound = "source.not_found";

    /// <summary>The link answered 401 or 403 (for example an expired private link).</summary>
    public const string Denied = "source.denied";

    /// <summary>The link points at this machine or a link-local address.</summary>
    public const string ForbiddenAddress = "source.forbidden_address";

    /// <summary>The answer was larger than allowed.</summary>
    public const string TooLarge = "source.too_large";

    /// <summary>The answer was not a calendar NestSlate can read.</summary>
    public const string InvalidCalendar = "source.invalid_ics";

    /// <summary>The address answered with something that is not an RSS or Atom feed.</summary>
    public const string InvalidFeed = "source.invalid_feed";

    /// <summary>MET asked us to slow down (429), or refused the request (403: missing or bad contact).</summary>
    public const string WeatherRefused = "weather.refused";

    /// <summary>Entur asked us to slow down (429), or refused the request (403).</summary>
    public const string TransitRefused = "transit.refused";

    /// <summary>Min Renovasjon refused the site administrator's key.</summary>
    public const string WasteRefused = "waste.refused";

    /// <summary>A Min Renovasjon address, but no key in Admin.</summary>
    public const string WasteOff = "waste_off";
}

/// <summary>A fetch that failed with one of <see cref="SourceErrors"/>.</summary>
/// <param name="code">The error code.</param>
public sealed class SourceException(string code) : Exception(code)
{
    /// <summary>The error code.</summary>
    public string Code { get; } = code;
}
