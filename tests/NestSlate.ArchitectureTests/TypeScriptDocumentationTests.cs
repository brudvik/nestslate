using System.Text.RegularExpressions;

namespace NestSlate.ArchitectureTests;

/// <summary>
/// Rule: everything exported from Angular source (classes, functions, interfaces, types, enums and constants) has a
/// JSDoc comment (<c>/** … */</c>) directly above it or above its decorator. .NET has the same rule through the
/// compiler: CS1591 is an error in <c>src/</c>.
/// </summary>
public sealed partial class TypeScriptDocumentationTests
{
    [GeneratedRegex(@"^export\s+(default\s+)?(abstract\s+)?(async\s+)?(class|interface|function|const|let|type|enum)\s+(\w+)")]
    private static partial Regex ExportPattern();

    [GeneratedRegex(@"^\s*@[A-Z]\w*\(")]
    private static partial Regex DecoratorStart();

    /// <summary>Every exported declaration in web/projects (except specs and public-api barrels) is documented.</summary>
    [Fact]
    public void Exported_typescript_declarations_have_jsdoc()
    {
        var missing = new List<string>();
        foreach (var file in Repository.Files("web/projects", ".ts").Where(f => !f.EndsWith(".spec.ts", StringComparison.Ordinal)))
        {
            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                var match = ExportPattern().Match(lines[i]);
                if (match.Success && !HasJsDocAbove(lines, i)) missing.Add($"{Repository.Relative(file)}:{i + 1} {match.Groups[5].Value}");
            }
        }

        Assert.True(missing.Count == 0, "Add a /** … */ comment above these exports:\n" + string.Join('\n', missing));
    }

    /// <summary>Walks up over blank lines and a decorator block, then expects the end of a JSDoc comment.</summary>
    private static bool HasJsDocAbove(string[] lines, int index)
    {
        var i = index - 1;
        while (i >= 0 && lines[i].Trim().Length == 0) i--;
        if (i >= 0 && lines[i].TrimEnd().EndsWith(')') && !lines[i].TrimStart().StartsWith('*'))
        {
            while (i >= 0 && !DecoratorStart().IsMatch(lines[i])) i--; // the start of the decorator, e.g. @Component(
            i--;
            while (i >= 0 && lines[i].Trim().Length == 0) i--;
        }
        return i >= 0 && lines[i].TrimEnd().EndsWith("*/", StringComparison.Ordinal);
    }
}
