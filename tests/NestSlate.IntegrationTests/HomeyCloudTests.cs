using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NestSlate.Application.Abstractions;
using NestSlate.Domain.SmartHome;
using NestSlate.Infrastructure.Persistence;
using NestSlate.Infrastructure.SmartHome;
using static NestSlate.IntegrationTests.ApplicationHost;

namespace NestSlate.IntegrationTests;

/// <summary>
/// Athom sign-in as Athom's own client does it, against a pretend Athom and Homey: code for tokens with the client in
/// a Basic header, the Homey found by its address, a delegation token for a Homey session, and a refused session
/// renewed from the (rotated) refresh token and saved encrypted.
/// </summary>
/// <param name="mysql">The shared container.</param>
public sealed class HomeyCloudTests(MySqlFixture mysql) : IClassFixture<MySqlFixture>
{
    private const string Homey = "http://192.168.86.118";

    /// <summary>A pretend Athom cloud and Homey.</summary>
    private sealed class Pretend : HttpMessageHandler
    {
        public int Sessions { get; private set; }
        public List<string> Calls { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var url = request.RequestUri!.ToString();
            var auth = request.Headers.Authorization?.ToString();
            var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(ct);
            Calls.Add($"{request.Method} {request.RequestUri!.AbsolutePath}");
            if (url == "https://api.athom.com/oauth2/token")
            {
                if (auth != "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("cid:sec"))) return new HttpResponseMessage(HttpStatusCode.Unauthorized);
                if (body.Contains("grant_type=authorization_code") && body.Contains("code=good")) return Json("""{"access_token":"A1","refresh_token":"R1","expires_in":3600}""");
                if (body.Contains("grant_type=refresh_token") && body.Contains("refresh_token=R1")) return Json("""{"access_token":"A2","refresh_token":"R2"}""");
                return new HttpResponseMessage(HttpStatusCode.BadRequest);
            }
            if (url == "https://api.athom.com/user/me" && auth == "Bearer A1")
                return Json("""{"homeys":[{"_id":"other","localUrl":"http://10.0.0.5"},{"_id":"h1","localUrl":"http://192.168.86.118"}]}""");
            if (url == "https://api.athom.com/delegation/token?audience=homey&homeyId=h1" && auth is "Bearer A1" or "Bearer A2") return Json("\"JWT\"");
            if (url == $"{Homey}/api/manager/users/login" && request.Headers.GetValues("X-Homey-ID").Single() == "h1" && body.Contains("\"JWT\""))
                return Json($"\"S{++Sessions}\"");
            if (url == $"{Homey}/api/manager/devices/device")
                return auth == $"Bearer S{Sessions}" && Sessions >= 2
                    ? Json("""{"d":{"id":"aaaaaaaa-1111","name":"Lampe","class":"light","capabilitiesObj":{"onoff":{"value":true}}}}""")
                    : new HttpResponseMessage(HttpStatusCode.Unauthorized);
            if (url == $"{Homey}/api/manager/zones/zone") return Json("{}");
            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }

        private static HttpResponseMessage Json(string json) => new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }

    [Fact]
    public async Task Signs_in_then_renews_a_refused_session_and_saves_it()
    {
        var p = await StartAsync(mysql);
        var (family, admin, _, _) = await MySqlFamilyContentTests.FamilyAsync(p);
        var pretend = new Pretend();
        var cloud = new HomeyCloud(new HttpClient(pretend), p.GetRequiredService<IServiceScopeFactory>());
        var gateway = new SmartHomeGateway(new HttpClient(pretend), TimeProvider.System, cloud);

        Assert.Equal("https://api.athom.com/oauth2/authorise?client_id=cid&redirect_uri=http%3A%2F%2Flocalhost%3A4200%2Fsmarthome%2Fhomey%2Fcallback&response_type=code&state=s1",
            gateway.HomeyLoginUrl("cid", "http://localhost:4200/smarthome/homey/callback", "s1"));
        var refused = await Assert.ThrowsAsync<SmartHomeException>(() => gateway.HomeySignInAsync("cid", "wrong", "good", "http://x", Homey, default));
        Assert.Equal("smarthome.refused", refused.Code);
        var credential = await gateway.HomeySignInAsync("cid", "sec", "good", "http://x", Homey, default);
        Assert.Equal(1, pretend.Sessions);

        var protector = p.GetRequiredService<ISecretProtector>();
        var connection = new SmartHomeConnection(family, SmartHomeProvider.Homey, Homey, protector.Protect("smarthome", credential), admin, DateTime.UtcNow);
        await using (var scope = p.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<NestSlateDbContext>();
            db.SmartHomeConnections.Add(connection);
            await db.SaveChangesAsync();
        }

        // The first session is refused by the Homey; a new one is made from the refresh token, and the rotated one saved.
        var things = await gateway.EntitiesAsync(new SmartHomeTarget(connection.Id, SmartHomeProvider.Homey, Homey, credential), fresh: true, default);
        Assert.Equal("on", Assert.Single(things).State);
        Assert.Equal(2, pretend.Sessions);
        await using (var scope = p.CreateAsyncScope())
        {
            var saved = await scope.ServiceProvider.GetRequiredService<NestSlateDbContext>().SmartHomeConnections.AsNoTracking().SingleAsync(c => c.Id == connection.Id);
            var stored = HomeyCloud.Read(protector.Unprotect("smarthome", saved.TokenProtected));
            Assert.Equal(("R2", "S2", "h1"), (stored.RefreshToken, stored.Session, stored.HomeyId));
        }
    }
}
