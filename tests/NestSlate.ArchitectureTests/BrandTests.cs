using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace NestSlate.ArchitectureTests;

/// <summary>
/// Rule: everything follows the brand in <c>assets/</c>. Colours come only from <c>assets/colors/palette.json</c>,
/// declared once in <c>web/styles/_palette.scss</c>; logos and icons are copies of <c>assets/</c> (web/brand).
/// </summary>
public sealed partial class BrandTests
{
    private const string PaletteScss = "web/styles/_palette.scss";

    [GeneratedRegex(@"#[0-9a-fA-F]{6}\b|#[0-9a-fA-F]{3}\b(?![-\w])")]
    private static partial Regex HexColour();

    [GeneratedRegex(@"\b(rgba?|hsla?)\s*\(")]
    private static partial Regex FunctionalColour();

    [GeneratedRegex(@"(--ns-[\w-]+):\s*(#[0-9a-fA-F]{6})")]
    private static partial Regex PaletteEntry();

    /// <summary><c>_palette.scss</c> declares exactly the colours of <c>palette.json</c>, with the same values.</summary>
    [Fact]
    public void Palette_scss_matches_palette_json()
    {
        var json = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(Repository.Root, "assets/colors/palette.json")))!;
        var expected = json.ToDictionary(kv => "--ns-" + kv.Key, kv => kv.Value.ToUpperInvariant());
        var actual = PaletteEntry().Matches(File.ReadAllText(Path.Combine(Repository.Root, PaletteScss)))
            .ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value.ToUpperInvariant());

        Assert.Equal(expected.OrderBy(kv => kv.Key), actual.OrderBy(kv => kv.Key));
    }

    /// <summary>No stylesheet or component outside <c>_palette.scss</c> contains a colour literal.</summary>
    [Fact]
    public void Colours_are_only_declared_in_the_palette()
    {
        var offenders = Repository.Files("web", ".scss", ".ts", ".html")
            .Where(f => Repository.Relative(f) != PaletteScss && !Repository.Relative(f).StartsWith("web/brand/", StringComparison.Ordinal))
            .Where(f => File.ReadAllText(f) is var text && (HexColour().IsMatch(text) || FunctionalColour().IsMatch(text)))
            .Select(Repository.Relative)
            .ToList();

        Assert.True(offenders.Count == 0,
            "Use the palette's custom properties (var(--ns-…)) or color-mix() instead of colour literals in:\n" + string.Join('\n', offenders));
    }

    /// <summary><c>web/brand</c> holds exact copies of the logos, icons and palette in <c>assets/</c>.</summary>
    [Theory]
    [InlineData("svg", "*.svg")]
    [InlineData("ico", "*.*")]
    [InlineData("colors", "palette.json")]
    public void Web_brand_is_an_exact_copy_of_assets(string folder, string pattern)
    {
        var source = Path.Combine(Repository.Root, "assets", folder);
        var copy = Path.Combine(Repository.Root, "web", "brand", folder);
        var files = Directory.GetFiles(source, pattern).Select(Path.GetFileName).Where(n => n is not null).ToList();

        Assert.NotEmpty(files);
        foreach (var name in files)
        {
            var copied = Path.Combine(copy, name!);
            Assert.True(File.Exists(copied), $"web/brand/{folder}/{name} is missing. Run: node web/scripts/sync-brand.mjs");
            Assert.True(Hash(Path.Combine(source, name!)).SequenceEqual(Hash(copied)),
                $"web/brand/{folder}/{name} differs from assets/. Run: node web/scripts/sync-brand.mjs");
        }
    }

    private static byte[] Hash(string path) => SHA256.HashData(File.ReadAllBytes(path));
}
