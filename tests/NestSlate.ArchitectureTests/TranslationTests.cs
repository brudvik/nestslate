using System.Text.Json;

namespace NestSlate.ArchitectureTests;

/// <summary>
/// Rule: everything user-facing exists in Norwegian (nb) and English (en). Each pair of translation files must have
/// exactly the same keys, so no text is missing in one language.
/// </summary>
public sealed class TranslationTests
{
    /// <summary>Folders holding <c>nb.json</c>/<c>en.json</c> (Angular) or <c>*.nb.json</c>/<c>*.en.json</c> (.NET).</summary>
    public static TheoryData<string, string> Pairs()
    {
        var data = new TheoryData<string, string>();
        foreach (var nb in Repository.Files("web/projects", ".json").Where(f => Path.GetFileName(f) == "nb.json"))
        {
            data.Add(Repository.Relative(nb), Repository.Relative(Path.Combine(Path.GetDirectoryName(nb)!, "en.json")));
        }
        foreach (var nb in Repository.Files("src", ".json").Where(f => f.EndsWith(".nb.json", StringComparison.Ordinal)))
        {
            data.Add(Repository.Relative(nb), Repository.Relative(nb[..^".nb.json".Length] + ".en.json"));
        }
        return data;
    }

    /// <summary>Both files of a pair have the same set of keys (nested keys flattened with dots).</summary>
    /// <param name="nb">The Norwegian file.</param>
    /// <param name="en">The English file.</param>
    [Theory]
    [MemberData(nameof(Pairs))]
    public void Norwegian_and_english_have_the_same_keys(string nb, string en)
    {
        var nbKeys = Keys(nb);
        var enKeys = Keys(en);
        Assert.True(nbKeys.SetEquals(enKeys),
            $"Only in {nb}: {string.Join(", ", nbKeys.Except(enKeys))}\nOnly in {en}: {string.Join(", ", enKeys.Except(nbKeys))}");
    }

    /// <summary>There is at least one pair, so the theory cannot pass by finding nothing.</summary>
    [Fact]
    public void Translation_files_are_found() => Assert.True(Pairs().Count >= 2);

    private static HashSet<string> Keys(string relative)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(Repository.Root, relative)));
        var keys = new HashSet<string>();
        Flatten(doc.RootElement, "", keys);
        return keys;
    }

    private static void Flatten(JsonElement element, string prefix, HashSet<string> keys)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            keys.Add(prefix);
            return;
        }
        foreach (var property in element.EnumerateObject())
        {
            Flatten(property.Value, prefix.Length == 0 ? property.Name : $"{prefix}.{property.Name}", keys);
        }
    }
}
