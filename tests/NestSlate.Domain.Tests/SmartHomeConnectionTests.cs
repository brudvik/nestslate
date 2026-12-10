using NestSlate.Domain.Common;
using NestSlate.Domain.SmartHome;

namespace NestSlate.Domain.Tests;

/// <summary>Only plain http(s) addresses are stored, without credentials, queries or fragments.</summary>
public sealed class SmartHomeConnectionTests
{
    [Theory]
    [InlineData("http://192.168.1.20", "http://192.168.1.20")]
    [InlineData(" https://ha.example.no:8123/ ", "https://ha.example.no:8123")]
    [InlineData("http://proxy.local/homeassistant/", "http://proxy.local/homeassistant")]
    public void Good_addresses_are_tidied(string typed, string stored) => Assert.Equal(stored, SmartHomeConnection.NormalizeUrl(typed));

    [Theory]
    [InlineData("")]
    [InlineData("192.168.1.20")]
    [InlineData("ftp://192.168.1.20")]
    [InlineData("file:///etc/passwd")]
    [InlineData("http://user:pass@192.168.1.20")]
    [InlineData("http://192.168.1.20/?x=1")]
    [InlineData("http://192.168.1.20/#x")]
    public void Bad_addresses_are_refused(string typed) =>
        Assert.Equal("smarthome.invalid_url", Assert.Throws<DomainException>(() => SmartHomeConnection.NormalizeUrl(typed)).Code);
}
