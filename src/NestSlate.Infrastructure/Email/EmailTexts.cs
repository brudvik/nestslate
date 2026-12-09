using System.Collections.Frozen;
using System.Text.Json;

namespace NestSlate.Infrastructure.Email;

/// <summary>
/// Translated texts for e-mail, read from the embedded <c>Email/Resources/email.{nb,en}.json</c>.
/// Every key must exist in both languages; an architecture test checks it.
/// </summary>
public static class EmailTexts
{
    /// <summary>Supported languages; the first is the fallback.</summary>
    public static readonly IReadOnlyList<string> Languages = ["nb", "en"];

    private static readonly FrozenDictionary<string, FrozenDictionary<string, string>> Catalog =
        Languages.ToFrozenDictionary(lang => lang, Load);

    /// <summary>Returns a text with <c>{name}</c> placeholders filled in.</summary>
    /// <param name="language">Wanted language; anything unknown falls back to Norwegian.</param>
    /// <param name="key">Text key, for example <c>signInCode.subject</c>.</param>
    /// <param name="values">Placeholder values by name.</param>
    /// <returns>The text.</returns>
    public static string Get(string? language, string key, IReadOnlyDictionary<string, string>? values = null)
    {
        var texts = Catalog.GetValueOrDefault(language ?? "") ?? Catalog[Languages[0]];
        var text = texts.TryGetValue(key, out var t) ? t : throw new KeyNotFoundException($"E-mail text '{key}' is missing.");
        foreach (var (name, value) in values ?? FrozenDictionary<string, string>.Empty)
        {
            text = text.Replace("{" + name + "}", value, StringComparison.Ordinal);
        }
        return text;
    }

    private static FrozenDictionary<string, string> Load(string language)
    {
        var name = $"NestSlate.Infrastructure.Email.Resources.email.{language}.json";
        using var stream = typeof(EmailTexts).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Embedded resource '{name}' is missing.");
        return JsonSerializer.Deserialize<Dictionary<string, string>>(stream)!.ToFrozenDictionary();
    }
}
