using System.Security.Cryptography;
using NestSlate.Infrastructure.Updates;

namespace NestSlate.Updater.Tests;

/// <summary>Only packages signed with the release key pass, and an update keeps what the server's owner set.</summary>
public sealed class SignatureAndFilesTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("nestslate-updater-").FullName;

    /// <summary>Signs a file the way <c>build/package.ps1</c> does.</summary>
    internal static byte[] Sign(ECDsa key, string path) =>
        key.SignHash(SHA256.HashData(File.ReadAllBytes(path)), DSASignatureFormat.Rfc3279DerSequence);

    [Fact]
    public void Only_the_release_key_and_an_unchanged_package_pass()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var other = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var package = Path.Combine(_dir, "p.zip");
        File.WriteAllText(package, "release");
        var check = new PackageSignature(key.ExportSubjectPublicKeyInfoPem());

        Assert.True(check.IsValid(package, Sign(key, package)));
        Assert.False(check.IsValid(package, Sign(other, package)));
        var signature = Sign(key, package);
        File.WriteAllText(package, "tampered");
        Assert.False(check.IsValid(package, signature));
        Assert.False(new PackageSignature(null).IsValid(package, signature));
    }

    [Fact]
    public async Task Mirroring_replaces_files_but_keeps_the_servers_own()
    {
        var source = Directory.CreateDirectory(Path.Combine(_dir, "new")).FullName;
        var target = Directory.CreateDirectory(Path.Combine(_dir, "app")).FullName;
        File.WriteAllText(Path.Combine(source, "NestSlate.Api.dll"), "v2");
        File.WriteAllText(Path.Combine(source, "web.config"), "package");
        Directory.CreateDirectory(Path.Combine(source, "wwwroot"));
        File.WriteAllText(Path.Combine(source, "wwwroot", "main.js"), "v2");
        File.WriteAllText(Path.Combine(target, "NestSlate.Api.dll"), "v1");
        File.WriteAllText(Path.Combine(target, "Old.dll"), "v1");
        File.WriteAllText(Path.Combine(target, "web.config"), "mine");
        File.WriteAllText(Path.Combine(target, "appsettings.Production.json"), "{}");

        await AppFiles.MirrorAsync(source, target, CancellationToken.None);

        Assert.Equal("v2", File.ReadAllText(Path.Combine(target, "NestSlate.Api.dll")));
        Assert.Equal("v2", File.ReadAllText(Path.Combine(target, "wwwroot", "main.js")));
        Assert.Equal("mine", File.ReadAllText(Path.Combine(target, "web.config")));
        Assert.True(File.Exists(Path.Combine(target, "appsettings.Production.json")));
        Assert.False(File.Exists(Path.Combine(target, "Old.dll")));
    }

    [Theory]
    [InlineData("v1.4.0", "1.3.9", true)]
    [InlineData("1.4.0", "1.4.0", false)]
    [InlineData("1.10.0", "1.9.0", true)]
    [InlineData("1.0.0", "0.0.0", true)]
    [InlineData("nonsense", "0.0.0", false)]
    public void Releases_are_compared_by_number(string candidate, string current, bool newer) =>
        Assert.Equal(newer, ReleaseVersion.IsNewer(candidate, current));

    [Fact]
    public void A_request_is_taken_once()
    {
        var files = new UpdateFiles(_dir);
        files.WriteRequest(new UpdateRequest("install", "1.4.0", Guid.NewGuid(), DateTime.UtcNow));
        Assert.Equal("1.4.0", files.TakeRequest()?.Version);
        Assert.Null(files.TakeRequest());
    }

    /// <inheritdoc />
    public void Dispose() => Directory.Delete(_dir, recursive: true);
}
