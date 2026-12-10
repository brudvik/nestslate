using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NestSlate.Application.Abstractions;
using NestSlate.Infrastructure.Persistence;

namespace NestSlate.Infrastructure.SmartHome;

/// <summary>
/// What is stored, encrypted, for a Homey reached through an Athom account: the API client, the refresh token, which
/// Homey, and the Homey session in use. Homeys without local API keys (Homey Pro Early 2019) can only be reached so.
/// </summary>
/// <param name="ClientId">The API client from Homey Developer Tools.</param>
/// <param name="ClientSecret">Its secret.</param>
/// <param name="RefreshToken">Athom's refresh token; Athom may replace it at each use.</param>
/// <param name="HomeyId">The Homey.</param>
/// <param name="Session">The Homey's own session token, used as <c>Bearer</c> on the local API.</param>
internal sealed record HomeyCloudCredential(string ClientId, string ClientSecret, string RefreshToken, string HomeyId, string? Session);

/// <summary>
/// Athom's cloud sign-in for Homey, as Athom's own <c>homey-api</c> package does it: OAuth2 code for tokens
/// (<c>POST /oauth2/token</c>, client in a Basic header), the account's Homeys (<c>GET /user/me</c>), a delegation token
/// for one Homey (<c>POST /delegation/token?audience=homey</c>), and that token for a session on the Homey itself
/// (<c>POST /api/manager/users/login</c>). After that everything goes to the Homey on the home network. When the
/// Homey refuses the session, a new one is made from the refresh token and saved, one at a time per connection.
/// </summary>
/// <param name="http">The client from <see cref="SmartHomeHttp.Create"/>.</param>
/// <param name="scopes">For saving renewed credentials.</param>
internal sealed class HomeyCloud(HttpClient http, IServiceScopeFactory scopes)
{
    /// <summary>Athom's cloud API.</summary>
    public const string Api = "https://api.athom.com";

    // Matches SmartHomeAccess.Purpose in the application layer: the connection's key is encrypted with it.
    private const string Purpose = "smarthome";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly ConcurrentDictionary<Guid, SemaphoreSlim> locks = new();
    private readonly ConcurrentDictionary<Guid, HomeyCloudCredential> latest = new();

    /// <summary>Whether a stored key is an Athom credential rather than a local API key.</summary>
    /// <param name="token">The decrypted key.</param>
    /// <returns>Whether it is.</returns>
    public static bool IsCredential(string token) => token.StartsWith('{');

    /// <summary>Reads a stored credential.</summary>
    /// <param name="token">The decrypted key.</param>
    /// <returns>The credential.</returns>
    public static HomeyCloudCredential Read(string token) =>
        JsonSerializer.Deserialize<HomeyCloudCredential>(token, Json) ?? throw new SmartHomeException("smarthome.refused");

    /// <summary>Where to send the administrator to sign in.</summary>
    /// <param name="clientId">The API client.</param>
    /// <param name="redirectUri">The callback registered on the client.</param>
    /// <param name="state">The value that must come back.</param>
    /// <returns>The address.</returns>
    public static string LoginUrl(string clientId, string redirectUri, string state) =>
        $"{Api}/oauth2/authorise?client_id={Uri.EscapeDataString(clientId)}&redirect_uri={Uri.EscapeDataString(redirectUri)}"
        + $"&response_type=code&state={Uri.EscapeDataString(state)}";

    /// <summary>Finishes a sign-in: tokens, the Homey at the address given, and a first session on it.</summary>
    /// <param name="clientId">The API client.</param>
    /// <param name="clientSecret">Its secret.</param>
    /// <param name="code">The code Athom sent back.</param>
    /// <param name="redirectUri">The callback used.</param>
    /// <param name="baseUrl">The Homey's address on the home network.</param>
    /// <param name="ct">Cancellation.</param>
    /// <returns>The credential to store, as text.</returns>
    public async Task<string> SignInAsync(string clientId, string clientSecret, string code, string redirectUri, string baseUrl, CancellationToken ct)
    {
        var (access, refresh) = await TokenAsync(clientId, clientSecret,
            [new("grant_type", "authorization_code"), new("code", code), new("redirect_uri", redirectUri)], ct);
        var homeyId = await ChooseHomeyAsync(access, baseUrl, ct);
        var session = await SessionAsync(access, homeyId, baseUrl, ct);
        return JsonSerializer.Serialize(new HomeyCloudCredential(clientId, clientSecret,
            refresh ?? throw new SmartHomeException("smarthome.invalid_answer"), homeyId, session), Json);
    }

    /// <summary>
    /// A new Homey session after the Homey refused <paramref name="refused"/>. If another request already renewed it,
    /// that session is used; otherwise Athom is asked and the new credential saved.
    /// </summary>
    /// <param name="target">The connection.</param>
    /// <param name="refused">The session the Homey refused.</param>
    /// <param name="ct">Cancellation.</param>
    /// <returns>The session to use.</returns>
    public async Task<string> RenewAsync(SmartHomeTarget target, string? refused, CancellationToken ct)
    {
        var gate = locks.GetOrAdd(target.ConnectionId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        try
        {
            var stored = Read(target.Token);
            var current = latest.TryGetValue(target.ConnectionId, out var known) && known.ClientId == stored.ClientId && known.HomeyId == stored.HomeyId
                ? known : stored;
            if (current.Session is { } fresh && fresh != refused) return fresh;
            var (access, refresh) = await TokenAsync(current.ClientId, current.ClientSecret,
                [new("grant_type", "refresh_token"), new("refresh_token", current.RefreshToken)], ct);
            var session = await SessionAsync(access, current.HomeyId, target.BaseUrl, ct);
            var next = current with { RefreshToken = refresh ?? current.RefreshToken, Session = session };
            if (target.ConnectionId != Guid.Empty)
            {
                latest[target.ConnectionId] = next;
                await SaveAsync(target.ConnectionId, next, ct);
            }
            return session;
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<(string Access, string? Refresh)> TokenAsync(string clientId, string clientSecret, KeyValuePair<string, string>[] form, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{Api}/oauth2/token") { Content = new FormUrlEncodedContent(form) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"{clientId}:{clientSecret}")));
        using var doc = JsonDocument.Parse(await SendAsync(request, ct));
        var access = Text(doc.RootElement, "access_token") ?? throw new SmartHomeException("smarthome.invalid_answer");
        return (access, Text(doc.RootElement, "refresh_token"));
    }

    private async Task<string> ChooseHomeyAsync(string access, string baseUrl, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{Api}/user/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", access);
        using var doc = JsonDocument.Parse(await SendAsync(request, ct));
        if (!doc.RootElement.TryGetProperty("homeys", out var list) || list.ValueKind != JsonValueKind.Array) throw new SmartHomeException("smarthome.no_homey");
        var homeys = list.EnumerateArray().Select(h => (Id: Text(h, "_id") ?? Text(h, "id"), Local: Text(h, "localUrl"), Secure: Text(h, "localUrlSecure")))
            .Where(h => h.Id is not null).ToList();
        if (homeys.Count == 0) throw new SmartHomeException("smarthome.no_homey");
        var host = new Uri(baseUrl).Host;
        var dashed = host.Replace('.', '-');
        var match = homeys.FirstOrDefault(h => HostOf(h.Local) == host || HostOf(h.Secure)?.StartsWith(dashed + ".", StringComparison.Ordinal) == true);
        // One Homey on the account is the one meant, whatever address it reports; with several, the address decides.
        return match.Id ?? (homeys.Count == 1 ? homeys[0].Id! : throw new SmartHomeException("smarthome.no_homey"));
    }

    private async Task<string> SessionAsync(string access, string homeyId, string baseUrl, CancellationToken ct)
    {
        using var delegation = new HttpRequestMessage(HttpMethod.Post,
            $"{Api}/delegation/token?audience=homey&homeyId={Uri.EscapeDataString(homeyId)}") { Content = JsonContent.Create(new { }) };
        delegation.Headers.Authorization = new AuthenticationHeaderValue("Bearer", access);
        var jwt = TokenText(await SendAsync(delegation, ct));
        using var login = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/api/manager/users/login") { Content = JsonContent.Create(new { token = jwt }) };
        login.Headers.Add("X-Homey-ID", homeyId);
        return TokenText(await SendAsync(login, ct));
    }

    private async Task SaveAsync(Guid connectionId, HomeyCloudCredential credential, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var sealedToken = scope.ServiceProvider.GetRequiredService<ISecretProtector>().Protect(Purpose, JsonSerializer.Serialize(credential, Json));
        await scope.ServiceProvider.GetRequiredService<NestSlateDbContext>().SmartHomeConnections.Where(c => c.Id == connectionId)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.TokenProtected, sealedToken), ct);
    }

    private async Task<string> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, ct);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            throw e.InnerException as SmartHomeException ?? new SmartHomeException("smarthome.unreachable");
        }
        using (response)
        {
            if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                throw new SmartHomeException("smarthome.refused");
            if (!response.IsSuccessStatusCode) throw new SmartHomeException("smarthome.invalid_answer");
            return await response.Content.ReadAsStringAsync(ct);
        }
    }

    // Athom and Homey answer with a JSON string, or an object holding it; both are accepted.
    private static string TokenText(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            var text = root.ValueKind == JsonValueKind.String ? root.GetString() : Text(root, "token") ?? Text(root, "result") ?? Text(root, "access_token");
            return string.IsNullOrEmpty(text) ? throw new SmartHomeException("smarthome.invalid_answer") : text;
        }
        catch (JsonException)
        {
            throw new SmartHomeException("smarthome.invalid_answer");
        }
    }

    private static string? HostOf(string? url) => Uri.TryCreate(url, UriKind.Absolute, out var u) ? u.Host : null;

    private static string? Text(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
