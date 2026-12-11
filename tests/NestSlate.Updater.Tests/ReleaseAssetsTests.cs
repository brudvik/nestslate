namespace NestSlate.Updater.Tests;

/// <summary>The updater picks the package of the release's own version by name, and nothing else.</summary>
public sealed class ReleaseAssetsTests
{
    [Theory]
    [InlineData("NestSlate.1.4.0.2026-12-11.zip", true)]
    [InlineData("NestSlate.1.4.0.2027-01-02.zip", true)]
    [InlineData("NestSlate.1.4.0.2026-12-11.zip.sig", false)]
    [InlineData("NestSlate.Updater.1.4.0.2026-12-11.zip", false)]
    [InlineData("NestSlate.1.3.0.2026-12-11.zip", false)]
    [InlineData("NestSlate.1.4.01.2026-12-11.zip", false)]
    [InlineData("NestSlate.1x4x0.2026-12-11.zip", false)]
    [InlineData("nestslate-1.4.0.zip", false)]
    [InlineData("NestSlate.1.4.0.zip", false)]
    public void Only_the_package_of_the_version_matches(string name, bool expected) =>
        Assert.Equal(expected, ReleaseAssets.IsPackage(name, "1.4.0"));

    [Fact]
    public void The_signature_is_the_package_name_with_sig() =>
        Assert.Equal("NestSlate.1.4.0.2026-12-11.zip.sig", ReleaseAssets.SignatureOf("NestSlate.1.4.0.2026-12-11.zip"));
}
