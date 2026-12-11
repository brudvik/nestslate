using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace NestSlate.Sources;

/// <summary>One headline from a news feed.</summary>
/// <param name="Title">The headline, as plain text.</param>
/// <param name="Link">The article, an http(s) address, or <c>null</c>.</param>
/// <param name="PublishedUtc">When it was published, if the feed says.</param>
/// <param name="Summary">The first sentences, as plain text, or <c>null</c>.</param>
public sealed record FeedItem(string Title, string? Link, DateTime? PublishedUtc, string? Summary);

/// <summary>
/// Reads RSS 2.0, RSS 1.0 (RDF) and Atom into headlines, newest first. XML is read without DTDs or external entities,
/// HTML in titles and summaries becomes plain text, and only http(s) links are kept, so nothing from the feed is ever
/// shown as markup or followed as script.
/// </summary>
public static partial class FeedReader
{
    /// <summary>The most headlines kept.</summary>
    public const int MaxItems = 20;

    /// <summary>The longest summary kept, in characters.</summary>
    public const int MaxSummary = 240;

    private static readonly XmlReaderSettings Safe = new()
    {
        DtdProcessing = DtdProcessing.Ignore, XmlResolver = null, MaxCharactersFromEntities = 1024, IgnoreComments = true,
    };

    /// <summary>Reads a feed.</summary>
    /// <param name="xml">The document.</param>
    /// <returns>The feed's title and its headlines, newest first.</returns>
    /// <exception cref="SourceException"><see cref="SourceErrors.InvalidFeed"/>.</exception>
    public static (string? Title, IReadOnlyList<FeedItem> Items) Read(string xml)
    {
        XDocument doc;
        try
        {
            using var reader = XmlReader.Create(new StringReader(xml), Safe);
            doc = XDocument.Load(reader);
        }
        catch (XmlException)
        {
            throw new SourceException(SourceErrors.InvalidFeed);
        }
        var root = doc.Root ?? throw new SourceException(SourceErrors.InvalidFeed);
        (string? Title, IEnumerable<FeedItem> Items) read = root.Name.LocalName switch
        {
            "rss" => (Child(root.Element("channel"), "title"), (root.Element("channel")?.Elements("item") ?? []).Select(Rss)),
            "RDF" => (Child(Local(root, "channel").FirstOrDefault(), "title"), Local(root, "item").Select(Rss)),
            "feed" => (Child(root, "title"), Local(root, "entry").Select(Atom)),
            _ => throw new SourceException(SourceErrors.InvalidFeed),
        };
        var items = read.Items.Where(i => i.Title.Length > 0)
            .OrderByDescending(i => i.PublishedUtc ?? DateTime.MinValue).Take(MaxItems).ToList();
        return (read.Title is { Length: > 0 } t ? Plain(t, 120) : null, items);
    }

    private static FeedItem Rss(XElement item) => new(
        Plain(Child(item, "title") ?? "", 200), Web(Child(item, "link")),
        Date(Child(item, "pubDate") ?? Child(item, "date")), Summary(Child(item, "description")));

    private static FeedItem Atom(XElement entry)
    {
        var links = Local(entry, "link").ToList();
        var link = links.FirstOrDefault(l => (string?)l.Attribute("rel") is null or "alternate") ?? links.FirstOrDefault();
        return new FeedItem(Plain(Child(entry, "title") ?? "", 200), Web((string?)link?.Attribute("href")),
            Date(Child(entry, "published") ?? Child(entry, "updated")), Summary(Child(entry, "summary") ?? Child(entry, "content")));
    }

    private static IEnumerable<XElement> Local(XElement parent, string name) => parent.Elements().Where(e => e.Name.LocalName == name);

    private static string? Child(XElement? parent, string name) => parent?.Elements().FirstOrDefault(e => e.Name.LocalName == name)?.Value;

    private static string? Web(string? url) =>
        Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var u) && u.Scheme is "http" or "https" ? u.AbsoluteUri : null;

    private static DateTime? Date(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var t = text.Trim();
        // RSS uses RFC 822 with zone names; .NET reads "GMT" and offsets, so the common US names become offsets first.
        t = Zone().Replace(t, m => m.Value switch { "EST" => "-0500", "EDT" => "-0400", "CST" => "-0600", "CDT" => "-0500", "PST" => "-0800", "PDT" => "-0700", "UT" or "Z" => "+0000", _ => m.Value });
        return DateTimeOffset.TryParse(t, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.AssumeUniversal, out var d)
            ? d.UtcDateTime : null;
    }

    private static string? Summary(string? html) => string.IsNullOrWhiteSpace(html) ? null : Plain(html, MaxSummary) is { Length: > 0 } s ? s : null;

    private static string Plain(string html, int max)
    {
        var text = WebUtility.HtmlDecode(Tags().Replace(html, " "));
        text = Spaces().Replace(text, " ").Trim();
        return text.Length <= max ? text : text[..(max - 1)].TrimEnd() + "…";
    }

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex Tags();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"\b(EST|EDT|CST|CDT|PST|PDT|UT|Z)$")]
    private static partial Regex Zone();
}
