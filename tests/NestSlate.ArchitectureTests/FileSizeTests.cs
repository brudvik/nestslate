namespace NestSlate.ArchitectureTests;

/// <summary>
/// Rule: no hand-written source file is longer than 300 lines, in .NET or Angular, tests included. A file that grows
/// towards the limit is split by responsibility before more is added. EF Core migrations are generated and not counted.
/// </summary>
public sealed class FileSizeTests
{
    /// <summary>The limit, in lines.</summary>
    public const int Limit = 300;

    private static readonly string[] Extensions = [".cs", ".ts", ".html", ".scss", ".mjs", ".ps1"];

    /// <summary>Every source file in src, tests, web and scripts is at most <see cref="Limit"/> lines.</summary>
    [Fact]
    public void No_source_file_is_longer_than_300_lines()
    {
        var tooLong = new[] { "src", "tests", "web", "scripts", "build" }
            .SelectMany(folder => Repository.Files(folder, Extensions))
            .Select(f => (File: Repository.Relative(f), Lines: File.ReadLines(f).Count()))
            .Where(f => f.Lines > Limit)
            .Select(f => $"{f.File}: {f.Lines} lines")
            .ToList();

        Assert.True(tooLong.Count == 0,
            $"Split these files into smaller parts with one responsibility each (limit {Limit} lines):\n" + string.Join('\n', tooLong));
    }
}
