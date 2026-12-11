using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using Microsoft.Extensions.Logging.Abstractions;
using NestSlate.Application.Abstractions;
using NestSlate.Infrastructure.Persistence;
using NestSlate.Infrastructure.Updates;

namespace NestSlate.Updater.Tests;

/// <summary>A whole update against a fake GitHub and a fake NestSlate: installed when it answers, rolled back when not.</summary>
public sealed class UpdateRunnerTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("nestslate-root-").FullName;
    private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

    [Fact]
    public async Task A_signed_release_is_installed_when_NestSlate_answers()
    {
        var (runner, files, control) = Setup(healthy: true, signWith: _key);
        await runner.InstallAsync("1.1.0", CancellationToken.None);

        Assert.Equal(UpdatePhase.Done, files.ReadStatus()!.Phase);
        Assert.Equal("1.1.0", AppFiles.InstalledVersion(Path.Combine(_root, "app")));
        Assert.Equal("v2", File.ReadAllText(Path.Combine(_root, "app", "api", "NestSlate.Api.dll")));
        Assert.Equal(["stop", "start"], control.Calls);
    }

    [Fact]
    public async Task The_previous_version_comes_back_when_NestSlate_does_not_answer()
    {
        var (runner, files, _) = Setup(healthy: false, signWith: _key);
        await runner.InstallAsync("1.1.0", CancellationToken.None);

        var status = files.ReadStatus()!;
        Assert.Equal((UpdatePhase.RolledBack, "update.did_not_start"), (status.Phase, status.Error));
        Assert.Equal("1.0.0", AppFiles.InstalledVersion(Path.Combine(_root, "app")));
        Assert.Equal("v1", File.ReadAllText(Path.Combine(_root, "app", "api", "NestSlate.Api.dll")));
    }

    [Fact]
    public async Task A_package_signed_with_another_key_changes_nothing()
    {
        using var other = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var (runner, files, control) = Setup(healthy: true, signWith: other);
        await runner.InstallAsync("1.1.0", CancellationToken.None);

        Assert.Equal((UpdatePhase.Failed, "update.bad_signature"), (files.ReadStatus()!.Phase, files.ReadStatus()!.Error));
        Assert.Empty(control.Calls);
        Assert.Equal("1.0.0", AppFiles.InstalledVersion(Path.Combine(_root, "app")));
    }

    private (UpdateRunner Runner, UpdateFiles Files, FakeControl Control) Setup(bool healthy, ECDsa signWith)
    {
        var options = new UpdaterOptions { Root = _root, StartTimeout = TimeSpan.FromSeconds(1), HealthUrl = "http://nestslate/health" };
        Write(Path.Combine(options.AppPath, "api", "NestSlate.Api.dll"), "v1");
        Write(Path.Combine(options.AppPath, "workers", "NestSlate.Workers.dll"), "v1");
        Write(Path.Combine(options.AppPath, "VERSION"), "1.0.0");

        var package = Path.Combine(_root, "release.zip");
        var content = Directory.CreateDirectory(Path.Combine(_root, "release")).FullName;
        Write(Path.Combine(content, "api", "NestSlate.Api.dll"), "v2");
        Write(Path.Combine(content, "workers", "NestSlate.Workers.dll"), "v2");
        Write(Path.Combine(content, "VERSION"), "1.1.0");
        ZipFile.CreateFromDirectory(content, package);
        var signature = SignatureAndFilesTests.Sign(signWith, package);

        var github = new HttpClient(new Fake(request => request.RequestUri!.AbsolutePath switch
        {
            var p when p.EndsWith("/releases/latest") => Json("""
                {"tag_name":"v1.1.0","html_url":"https://github.com/r/releases/v1.1.0","draft":false,"prerelease":false,
                 "assets":[{"name":"NestSlate.1.1.0.2026-12-11.zip","browser_download_url":"https://dl/p.zip"},
                           {"name":"NestSlate.1.1.0.2026-12-11.zip.sig","browser_download_url":"https://dl/p.zip.sig"}]}
                """),
            "/p.zip" => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(File.ReadAllBytes(package)) },
            "/p.zip.sig" => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(signature) },
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        }));
        var health = new HttpClient(new Fake(_ =>
            new HttpResponseMessage(healthy || File.ReadAllText(Path.Combine(_root, "app", "VERSION")) == "1.0.0" ? HttpStatusCode.OK : HttpStatusCode.ServiceUnavailable)));
        var files = new UpdateFiles(options.DataPath);
        var control = new FakeControl();
        var store = new DatabaseSettingsStore(Path.Combine(options.DataPath, "database.json"), new PlainSecrets());
        var database = new DatabaseBackup(new DatabaseConnection(null, store, NullLogger<DatabaseConnection>.Instance), options,
            NullLogger<DatabaseBackup>.Instance);
        var runner = new UpdateRunner(new GitHubReleases(github, options), new PackageSignature(_key.ExportSubjectPublicKeyInfoPem()), control,
            database, files, health, options, NullLogger<UpdateRunner>.Instance);
        return (runner, files, control);
    }

    private static void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private static HttpResponseMessage Json(string json) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json") };

    /// <inheritdoc />
    public void Dispose()
    {
        _key.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    private sealed class Fake(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) => Task.FromResult(answer(request));
    }

    private sealed class FakeControl : IAppControl
    {
        public List<string> Calls { get; } = [];

        public string Platform => "test";

        public Task StopAsync(CancellationToken ct) { Calls.Add("stop"); return Task.CompletedTask; }

        public Task StartAsync(CancellationToken ct) { Calls.Add("start"); return Task.CompletedTask; }
    }

    private sealed class PlainSecrets : ISecretProtector
    {
        public string Protect(string purpose, string secret) => secret;

        public string Unprotect(string purpose, string protectedSecret) => protectedSecret;
    }
}
