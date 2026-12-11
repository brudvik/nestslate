using NestSlate.Sources;

namespace NestSlate.Sources.Tests;

/// <summary>RSS, RDF and Atom become plain-text headlines, newest first; markup, scripts and odd links are dropped.</summary>
public sealed class FeedReaderTests
{
    [Fact]
    public void Rss_items_become_plain_headlines_newest_first()
    {
        const string xml = """
        <?xml version="1.0" encoding="utf-8"?>
        <rss version="2.0"><channel><title>NRK &amp; co</title>
          <item><title>Eldre sak</title><link>https://nrk.no/1</link><pubDate>Mon, 07 Dec 2026 08:00:00 GMT</pubDate></item>
          <item><title><![CDATA[Ny <b>sak</b> &amp; mer]]></title><link>javascript:alert(1)</link>
            <pubDate>Thu, 10 Dec 2026 09:30:00 +0100</pubDate><description><![CDATA[<p>Første &quot;setning&quot;.</p><script>x</script>]]></description></item>
          <item><title>   </title></item>
        </channel></rss>
        """;
        var (title, items) = FeedReader.Read(xml);
        Assert.Equal("NRK & co", title);
        Assert.Equal(2, items.Count);
        Assert.Equal("Ny sak & mer", items[0].Title);
        Assert.Null(items[0].Link);
        Assert.Equal(new DateTime(2026, 12, 10, 8, 30, 0, DateTimeKind.Utc), items[0].PublishedUtc);
        Assert.Equal("Første \"setning\". x", items[0].Summary);
        Assert.Equal("https://nrk.no/1", items[1].Link);
    }

    [Fact]
    public void Atom_and_rdf_are_read()
    {
        const string atom = """
        <feed xmlns="http://www.w3.org/2005/Atom"><title>Skolen</title>
          <entry><title type="html">Juleavslutning</title><link rel="self" href="https://x/self"/><link href="https://x/jul"/>
            <updated>2026-12-09T12:00:00Z</updated><summary>Kl. 17</summary></entry>
        </feed>
        """;
        var entry = Assert.Single(FeedReader.Read(atom).Items);
        Assert.Equal(("Juleavslutning", "https://x/jul", "Kl. 17"), (entry.Title, entry.Link, entry.Summary));

        const string rdf = """
        <rdf:RDF xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#" xmlns="http://purl.org/rss/1.0/" xmlns:dc="http://purl.org/dc/elements/1.1/">
          <channel><title>Gammel</title></channel>
          <item><title>En</title><link>http://a/1</link><dc:date>2026-12-01T10:00:00+01:00</dc:date></item>
        </rdf:RDF>
        """;
        var (title, items) = FeedReader.Read(rdf);
        Assert.Equal("Gammel", title);
        Assert.Equal(new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc), Assert.Single(items).PublishedUtc);
    }

    [Theory]
    [InlineData("not xml")]
    [InlineData("<html><body>hei</body></html>")]
    [InlineData("<!DOCTYPE x [<!ENTITY e SYSTEM \"file:///etc/passwd\">]><rss><channel><item><title>&e;</title></item></channel></rss>")]
    public void Anything_else_is_refused(string xml) =>
        Assert.Equal(SourceErrors.InvalidFeed, Assert.Throws<SourceException>(() => FeedReader.Read(xml)).Code);
}
