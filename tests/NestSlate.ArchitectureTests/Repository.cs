namespace NestSlate.ArchitectureTests;

/// <summary>Finds the repository root and the hand-written source files the rules apply to.</summary>
internal static class Repository
{
    /// <summary>The repository root: the folder that holds <c>NestSlate.slnx</c>.</summary>
    public static string Root { get; } = FindRoot();

    /// <summary>Folders never scanned: build output, dependencies and generated code.</summary>
    private static readonly string[] Skipped = ["bin", "obj", "node_modules", "dist", ".angular", ".git", "Migrations", "TestResults"];

    /// <summary>All files under <paramref name="relativeFolder"/> with one of the extensions, skipping generated folders.</summary>
    /// <param name="relativeFolder">Folder relative to the root, for example <c>src</c>.</param>
    /// <param name="extensions">Extensions including the dot, for example <c>.cs</c>.</param>
    /// <returns>Absolute paths.</returns>
    public static IEnumerable<string> Files(string relativeFolder, params string[] extensions)
    {
        var start = Path.Combine(Root, relativeFolder);
        if (!Directory.Exists(start)) yield break;
        var pending = new Stack<string>([start]);
        while (pending.Count > 0)
        {
            var dir = pending.Pop();
            foreach (var sub in Directory.EnumerateDirectories(dir).Where(d => !Skipped.Contains(Path.GetFileName(d))))
            {
                pending.Push(sub);
            }
            foreach (var file in Directory.EnumerateFiles(dir).Where(f => extensions.Contains(Path.GetExtension(f))))
            {
                yield return file;
            }
        }
    }

    /// <summary>A path relative to the root with forward slashes, for readable failure messages.</summary>
    /// <param name="path">An absolute path.</param>
    /// <returns>The relative path.</returns>
    public static string Relative(string path) => Path.GetRelativePath(Root, path).Replace('\\', '/');

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "NestSlate.slnx"))) return dir.FullName;
        }
        throw new InvalidOperationException("NestSlate.slnx not found above the test output folder.");
    }
}
