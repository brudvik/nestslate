using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using NestSlate.Infrastructure.Persistence;

namespace NestSlate.IntegrationTests;

/// <summary>
/// The whole API over HTTP on MySQL 8.4: routing, JSON shape and middleware together, which the handler tests cannot
/// see. Enums must travel as names, because the Angular apps compare against <c>"Admin"</c> and <c>"Paired"</c>.
/// </summary>
/// <param name="mysql">The shared container.</param>
public sealed class MySqlApiTests(MySqlFixture mysql) : IClassFixture<MySqlFixture>
{
    private WebApplicationFactory<Program> Api() => new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
    {
        b.UseEnvironment("Development"); // migrates at start-up
        b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:NestSlate"] = mysql.ConnectionString,
            ["NestSlate:DataPath"] = Path.Combine(Path.GetTempPath(), "nestslate-tests", Guid.NewGuid().ToString("N")),
            ["Portal:Url"] = "https://nestslate.test",
        }));
    });

    /// <summary>A display asks for a code, then reports «Pairing» with the token it got; anything else is «Unknown».</summary>
    [Fact]
    public async Task Display_pairing_over_http()
    {
        await using var api = Api();
        var client = api.CreateClient();

        var start = await client.PostAsJsonAsync("/api/connect/sessions", new { deviceInfo = "Chrome · Android" });
        Assert.Equal(HttpStatusCode.OK, start.StatusCode);
        var started = await start.Content.ReadFromJsonAsync<JsonElement>();
        var code = started.GetProperty("code").GetString()!;
        Assert.Matches("^[2-9A-HJ-NP-Z]{4}-[2-9A-HJ-NP-Z]{4}$", code);
        Assert.Equal($"https://nestslate.test/connect/{code}", started.GetProperty("link").GetString());

        using var withToken = new HttpRequestMessage(HttpMethod.Get, "/api/display/status");
        withToken.Headers.Authorization = new AuthenticationHeaderValue("Bearer", started.GetProperty("token").GetString());
        var status = await (await client.SendAsync(withToken)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Pairing", status.GetProperty("state").GetString());

        var anonymous = await client.GetFromJsonAsync<JsonElement>("/api/display/status");
        Assert.Equal("Unknown", anonymous.GetProperty("state").GetString());
    }

    /// <summary>Approving needs a signed-in person, and the family pages need one too.</summary>
    [Fact]
    public async Task Approving_and_devices_need_sign_in()
    {
        await using var api = Api();
        var client = api.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var approve = await client.PostAsJsonAsync("/api/connect/requests/ABCD-EFGH/approve", new { familyId = Guid.NewGuid(), name = "Kjøkken" });
        Assert.Equal(HttpStatusCode.Unauthorized, approve.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"/api/families/{Guid.NewGuid()}/devices")).StatusCode);
    }

    /// <summary>What Admin › Overview reads from the database works on MySQL 8.4: version, connection and migrations.</summary>
    [Fact]
    public async Task Overview_reads_the_database()
    {
        await using var api = Api();
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<NestSlate.Infrastructure.Persistence.NestSlateDbContext>();
        var connection = scope.ServiceProvider.GetRequiredService<NestSlate.Infrastructure.Persistence.DatabaseConnection>();

        Assert.StartsWith("8.4.", await db.EnsureMySql84Async());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        var target = NestSlate.Infrastructure.Persistence.DatabaseSettings.FromConnectionString(connection.Current!).ToString();
        Assert.Contains("@", target);
        Assert.DoesNotContain("assword", target);
    }

    /// <summary>NestSlate Admin's endpoints refuse anyone who is not signed in, the migration above all.</summary>
    [Theory]
    [InlineData("GET", "/api/admin/system")]
    [InlineData("POST", "/api/admin/system/migrate")]
    [InlineData("GET", "/api/admin/sources")]
    [InlineData("PUT", "/api/admin/sources")]
    [InlineData("PUT", "/api/admin/sources/waste-key")]
    [InlineData("GET", "/api/addresses?q=Storgata")]
    [InlineData("GET", "/api/admin/updates")]
    [InlineData("POST", "/api/admin/updates/check")]
    [InlineData("POST", "/api/admin/updates/install")]
    [InlineData("GET", "/api/places?q=Horten")]
    [InlineData("GET", "/api/stops?q=Horten")]
    public async Task Admin_and_source_endpoints_need_sign_in(string method, string path)
    {
        await using var api = Api();
        var client = api.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var request = new HttpRequestMessage(new HttpMethod(method), path) { Content = JsonContent.Create(new { }) };
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(request)).StatusCode);
    }
}
