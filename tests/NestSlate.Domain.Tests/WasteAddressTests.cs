using NestSlate.Domain.Common;
using NestSlate.Domain.Sources;

namespace NestSlate.Domain.Tests;

/// <summary>A Min Renovasjon address is stored as its calendar link and read back from it.</summary>
public class WasteAddressTests
{
    [Fact]
    public void An_address_survives_its_link()
    {
        var address = WasteAddress.Create("3803", "Øvre Keisemark vei", 12345, 7);
        var url = address.CalendarUrl.AbsoluteUri;

        Assert.StartsWith(WasteAddress.ApiBase + "tommekalender/?kommunenr=3803&gatenavn=", url);
        Assert.Equal(address, WasteAddress.FromUrl(url));
    }

    [Theory]
    [InlineData("https://example.org/tommekalender/?kommunenr=3803&gatenavn=A&gatekode=1&husnr=1")]
    [InlineData("https://komteksky.norkart.no/MinRenovasjon.Api/api/fraksjoner/")]
    [InlineData("https://komteksky.norkart.no/MinRenovasjon.Api/api/tommekalender/?kommunenr=38&gatenavn=A&gatekode=1&husnr=1")]
    [InlineData("not a link")]
    public void Other_links_are_not_addresses(string url) => Assert.Null(WasteAddress.FromUrl(url));

    [Theory]
    [InlineData("380", "Storgata", 1, 1)]
    [InlineData("3803", " ", 1, 1)]
    [InlineData("3803", "Storgata", 0, 1)]
    [InlineData("38O3", "Storgata", 1, 1)]
    public void Bad_parts_are_refused(string municipality, string street, int code, int number) =>
        Assert.Equal("source.address_invalid",
            Assert.Throws<DomainException>(() => WasteAddress.Create(municipality, street, code, number)).Code);
}
