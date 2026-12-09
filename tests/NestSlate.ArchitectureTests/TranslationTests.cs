using System.Text.Json;
using System.Text.RegularExpressions;

namespace NestSlate.ArchitectureTests;

/// <summary>
/// Rule: everything user-facing exists in Norwegian (nb) and English (en). Each pair of translation files must have
/// exactly the same keys, so no text is missing in one language.
/// </summary>
public sealed partial class TranslationTests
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

    [GeneratedRegex(@"(?<!\{)\{\s*\w+\s*\}(?!\})")]
    private static partial Regex SingleBracePlaceholder();

    /// <summary>
    /// Angular texts use Transloco's <c>{{ name }}</c> placeholders; a single-brace <c>{name}</c> would be shown as is.
    /// (Server-side e-mail texts use <c>{name}</c> on purpose and are not checked here.)
    /// </summary>
    [Fact]
    public void Angular_texts_use_double_brace_placeholders()
    {
        var wrong = new List<string>();
        foreach (var file in Repository.Files("web/projects", ".json").Where(f => Path.GetFileName(f) is "nb.json" or "en.json"))
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(file));
            var values = new Dictionary<string, string>();
            Values(doc.RootElement, "", values);
            wrong.AddRange(values.Where(v => SingleBracePlaceholder().IsMatch(v.Value)).Select(v => $"{Repository.Relative(file)}: {v.Key}"));
        }
        Assert.True(wrong.Count == 0, "Use {{ name }} instead of {name} in:\n" + string.Join('\n', wrong));
    }

    private static void Values(JsonElement element, string prefix, Dictionary<string, string> values)
    {
        if (element.ValueKind == JsonValueKind.String) values[prefix] = element.GetString()!;
        else if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var p in element.EnumerateObject()) Values(p.Value, prefix.Length == 0 ? p.Name : $"{prefix}.{p.Name}", values);
        }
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
