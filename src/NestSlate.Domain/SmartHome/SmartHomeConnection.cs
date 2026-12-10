using NestSlate.Domain.Common;

namespace NestSlate.Domain.SmartHome;

/// <summary>The smart-home systems NestSlate can read from and, where a screen is allowed, switch things on and off in.</summary>
public enum SmartHomeProvider
{
    /// <summary>Homey Pro, through its local Web API and an API key made in the Homey app.</summary>
    Homey = 0,

    /// <summary>Home Assistant, through its REST API and a long-lived access token.</summary>
    HomeAssistant = 1,
}

/// <summary>
/// A family's connection to its smart-home system: where it answers and the key to use, which is stored encrypted and
/// never shown again. A family has at most one connection per system. Only family administrators set it up, since
/// the server will make requests to the address given.
/// </summary>
public sealed class SmartHomeConnection : AggregateRoot
{
    /// <summary>The longest address accepted.</summary>
    public const int MaxUrlLength = 200;

    private SmartHomeConnection() { }

    /// <summary>Connects a family to a system.</summary>
    /// <param name="familyId">The family.</param>
    /// <param name="provider">The system.</param>
    /// <param name="baseUrl">Where it answers, see <see cref="NormalizeUrl"/>.</param>
    /// <param name="tokenProtected">The key, already encrypted.</param>
    /// <param name="actorId">The administrator.</param>
    /// <param name="nowUtc">The current time.</param>
    public SmartHomeConnection(Guid familyId, SmartHomeProvider provider, string baseUrl, string tokenProtected, Guid actorId, DateTime nowUtc)
    {
        if (!Enum.IsDefined(provider)) throw new DomainException("smarthome.invalid_provider");
        FamilyId = familyId;
        Provider = provider;
        Update(baseUrl, tokenProtected, actorId, nowUtc);
    }

    /// <summary>The family.</summary>
    public Guid FamilyId { get; private set; }

    /// <summary>The system.</summary>
    public SmartHomeProvider Provider { get; private set; }

    /// <summary>Where it answers, such as <c>http://192.168.1.20</c> or <c>http://homeassistant.local:8123</c>.</summary>
    public string BaseUrl { get; private set; } = "";

    /// <summary>The key, encrypted with the purpose <c>smarthome</c>.</summary>
    public string TokenProtected { get; private set; } = "";

    /// <summary>Who set it up last.</summary>
    public Guid UpdatedBy { get; private set; }

    /// <summary>When it was set up last (UTC).</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Changes the address and key.</summary>
    /// <param name="baseUrl">Where it answers.</param>
    /// <param name="tokenProtected">The key, already encrypted.</param>
    /// <param name="actorId">The administrator.</param>
    /// <param name="nowUtc">The current time.</param>
    public void Update(string baseUrl, string tokenProtected, Guid actorId, DateTime nowUtc)
    {
        BaseUrl = NormalizeUrl(baseUrl);
        TokenProtected = string.IsNullOrEmpty(tokenProtected) ? throw new DomainException("smarthome.token_required") : tokenProtected;
        UpdatedBy = actorId;
        UpdatedAtUtc = nowUtc;
    }

    /// <summary>
    /// Checks an address: absolute http or https, no user name or password, no query or fragment. The path is kept, so
    /// Home Assistant behind a reverse proxy at a sub-path works. The trailing slash is dropped.
    /// </summary>
    /// <param name="url">The address as typed.</param>
    /// <returns>The address to store.</returns>
    /// <exception cref="DomainException"><c>smarthome.invalid_url</c>.</exception>
    public static string NormalizeUrl(string url)
    {
        var text = (url ?? "").Trim();
        if (text.Length is 0 or > MaxUrlLength || !Uri.TryCreate(text, UriKind.Absolute, out var uri)
            || uri.Scheme is not ("http" or "https") || uri.UserInfo.Length > 0 || uri.Query.Length > 0 || uri.Fragment.Length > 0)
            throw new DomainException("smarthome.invalid_url");
        return uri.GetLeftPart(UriPartial.Path).TrimEnd('/');
    }
}
