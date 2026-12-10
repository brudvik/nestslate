using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Configuration;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Devices;
using NestSlate.Application.Families;
using static NestSlate.IntegrationTests.ApplicationHost;

namespace NestSlate.IntegrationTests;

/// <summary>
/// The real-time half of NestSlate Connect through the real API host and a SignalR client: a waiting display hears
/// <c>paired</c>, a paired one hears <c>revoked</c> and is disconnected, and an unknown token is refused.
/// </summary>
/// <param name="mysql">The shared container.</param>
public sealed class MySqlDisplayHubTests(MySqlFixture mysql) : IClassFixture<MySqlFixture>
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

    private WebApplicationFactory<Program> Api() => new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
    {
        b.UseEnvironment("Development");
        b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:NestSlate"] = mysql.ConnectionString,
            ["NestSlate:DataPath"] = Path.Combine(Path.GetTempPath(), "nestslate-tests", Guid.NewGuid().ToString("N")),
        }));
    });

    private static HubConnection Hub(WebApplicationFactory<Program> api, string token) => new HubConnectionBuilder()
        .WithUrl(new Uri(api.Server.BaseAddress, "/hubs/display"), o =>
        {
            o.HttpMessageHandlerFactory = _ => api.Server.CreateHandler();
            o.Transports = HttpTransportType.LongPolling; // the test server has no WebSockets for this client
            o.AccessTokenProvider = () => Task.FromResult<string?>(token);
        })
        .Build();

    /// <summary>
    /// Starts the connection and waits until the server has finished <c>OnConnectedAsync</c> (joined the groups).
    /// <c>StartAsync</c> returns after the handshake, before that; under load the test could otherwise send its
    /// command first, and the message would go to a group the connection is not in yet. The server handles an
    /// invocation only after <c>OnConnectedAsync</c>, so calling a method the hub does not have, and waiting for
    /// its refusal, is the barrier.
    /// </summary>
    private static async Task ConnectAsync(HubConnection hub)
    {
        await hub.StartAsync();
        await Assert.ThrowsAsync<HubException>(() => hub.InvokeAsync("ready"));
    }

    /// <summary>Paired, then revoked: both arrive at once, and the revoked display's connection is closed.</summary>
    [Fact]
    public async Task Display_hears_paired_and_revoked()
    {
        await using var api = Api();
        var started = await (await api.CreateClient().PostAsJsonAsync("/api/connect/sessions", new { deviceInfo = "test" }))
            .Content.ReadFromJsonAsync<JsonElement>();
        var (code, token) = (started.GetProperty("code").GetString()!, started.GetProperty("token").GetString()!);

        await using var waiting = Hub(api, token);
        var paired = new TaskCompletionSource();
        waiting.On("paired", () => paired.TrySetResult());
        await ConnectAsync(waiting);

        var admin = await AccountAsync(api.Services, "Kari");
        var family = Guid.CreateVersion7();
        var device = Guid.CreateVersion7();
        await InScopeAsync(api.Services, d => d.Send(new CreateFamily(family, "Familien Berg", admin, "nb")));
        await InScopeAsync(api.Services, d => d.Send(new NestSlate.Application.Pairing.ApprovePairing(code, device, family, "Kjøkken", admin)));
        await paired.Task.WaitAsync(Wait);

        await using var board = Hub(api, token);
        var revoked = new TaskCompletionSource();
        var closed = new TaskCompletionSource();
        board.On("revoked", () => revoked.TrySetResult());
        board.Closed += _ => { closed.TrySetResult(); return Task.CompletedTask; };
        await ConnectAsync(board);

        await InScopeAsync(api.Services, d => d.Send(new RevokeDevice(family, device, admin)));
        await revoked.Task.WaitAsync(Wait);
        await closed.Task.WaitAsync(Wait);
    }

    /// <summary>A token the server does not know is disconnected straight away.</summary>
    [Fact]
    public async Task Unknown_token_is_refused()
    {
        await using var api = Api();
        await using var hub = Hub(api, SecretToken.New());
        var closed = new TaskCompletionSource();
        hub.Closed += _ => { closed.TrySetResult(); return Task.CompletedTask; };
        try
        {
            await hub.StartAsync();
        }
        catch
        {
            return; // refused during the handshake: also fine
        }
        await closed.Task.WaitAsync(Wait);
    }
}
