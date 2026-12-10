using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using NestSlate.Application.Abstractions;
using NestSlate.Domain.SmartHome;
using NestSlate.Sources;

namespace NestSlate.Infrastructure.SmartHome;

/// <summary>
/// <see cref="ISmartHomeGateway"/> for Homey Pro (local Web API, <c>Authorization: Bearer {API key}</c>) and Home
/// Assistant (REST API, long-lived token). Answers are kept <see cref="CacheFor"/> per connection, so every screen of a
/// family polling at once makes one request. Ids are checked before they become part of a path. Nothing the system
/// answers is passed on except the parsed values; errors become keys.
/// </summary>
/// <param name="http">The client from <see cref="SmartHomeHttp.Create"/>.</param>
/// <param name="time">The clock.</param>
internal sealed partial class SmartHomeGateway(HttpClient http, TimeProvider time) : ISmartHomeGateway
{
    /// <summary>How long an answer is kept.</summary>
    public static readonly TimeSpan CacheFor = TimeSpan.FromSeconds(15);

    private readonly ConcurrentDictionary<Guid, (DateTimeOffset At, IReadOnlyList<SmartHomeEntity> Entities)> cache = new();

    /// <inheritdoc />
    public async Task<IReadOnlyList<SmartHomeEntity>> EntitiesAsync(SmartHomeTarget target, bool fresh, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        if (!fresh && cache.TryGetValue(target.ConnectionId, out var kept) && now - kept.At < CacheFor) return kept.Entities;
        IReadOnlyList<SmartThing> things;
        try
        {
            things = target.Provider == SmartHomeProvider.Homey
                ? HomeyDevices.Read(await GetAsync(target, "/api/manager/devices/device", ct), await GetOptionalAsync(target, "/api/manager/zones/zone", ct))
                : HomeAssistantStates.Read(await GetAsync(target, "/api/states", ct));
        }
        catch (JsonException)
        {
            throw new SmartHomeException("smarthome.invalid_answer");
        }
        var entities = things.Select(t => new SmartHomeEntity(t.Id, t.Name, t.Zone, t.Kind, t.State, t.Unit, t.Switchable)).ToList();
        if (target.ConnectionId != Guid.Empty) cache[target.ConnectionId] = (now, entities);
        return entities;
    }

    /// <inheritdoc />
    public async Task SwitchAsync(SmartHomeTarget target, string entityId, bool on, CancellationToken ct)
    {
        using var request = target.Provider == SmartHomeProvider.Homey ? HomeySwitch(target, entityId, on) : HomeAssistantSwitch(target, entityId, on);
        await SendAsync(request, ct);
        // The next read asks again, so every screen sees the change on its next poll.
        cache.TryRemove(target.ConnectionId, out _);
    }

    private static HttpRequestMessage HomeySwitch(SmartHomeTarget target, string entityId, bool on)
    {
        var parts = entityId.Split(':');
        if (parts.Length != 2 || parts[1] != "onoff" || !HomeyId().IsMatch(parts[0])) throw new SmartHomeException("smarthome.not_found");
        return Request(HttpMethod.Put, target, $"/api/manager/devices/device/{parts[0]}/capability/onoff", new { value = on });
    }

    private static HttpRequestMessage HomeAssistantSwitch(SmartHomeTarget target, string entityId, bool on)
    {
        if (!EntityId().IsMatch(entityId)) throw new SmartHomeException("smarthome.not_found");
        var domain = entityId[..entityId.IndexOf('.')];
        if (!HomeAssistantStates.SwitchableDomains.Contains(domain)) throw new SmartHomeException("smarthome.not_found");
        return Request(HttpMethod.Post, target, $"/api/services/{domain}/{(on ? "turn_on" : "turn_off")}", new { entity_id = entityId });
    }

    private async Task<string> GetAsync(SmartHomeTarget target, string path, CancellationToken ct)
    {
        using var request = Request(HttpMethod.Get, target, path, null);
        return await SendAsync(request, ct);
    }

    // Zones need their own scope on a Homey API key; without it the devices are shown without rooms.
    private async Task<string?> GetOptionalAsync(SmartHomeTarget target, string path, CancellationToken ct)
    {
        try
        {
            return await GetAsync(target, path, ct);
        }
        catch (SmartHomeException e) when (e.Code == "smarthome.refused")
        {
            return null;
        }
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
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden) throw new SmartHomeException("smarthome.refused");
            if (!response.IsSuccessStatusCode) throw new SmartHomeException("smarthome.invalid_answer");
            try
            {
                return await response.Content.ReadAsStringAsync(ct);
            }
            catch (HttpRequestException)
            {
                throw new SmartHomeException("smarthome.invalid_answer");
            }
        }
    }

    private static HttpRequestMessage Request(HttpMethod method, SmartHomeTarget target, string path, object? body)
    {
        var request = new HttpRequestMessage(method, target.BaseUrl + path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", target.Token);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (body is not null) request.Content = JsonContent.Create(body);
        return request;
    }

    [GeneratedRegex("^[0-9a-fA-F-]{8,64}$")]
    private static partial Regex HomeyId();

    [GeneratedRegex("^[a-z_]+\\.[a-z0-9_]+$")]
    private static partial Regex EntityId();
}
