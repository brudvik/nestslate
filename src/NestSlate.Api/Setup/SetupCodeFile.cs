using Microsoft.Extensions.Options;
using NestSlate.Infrastructure.Identity;

namespace NestSlate.Api.Setup;

/// <summary>
/// Writes the setup code to a file in the API's folder, so whoever has access to the server finds it without reading
/// logs (on IIS there is no console). The file is removed as soon as setup is done. It lives outside <c>wwwroot</c>,
/// so it is never served.
/// </summary>
/// <param name="environment">Gives the content root the path is relative to.</param>
/// <param name="options">The setup settings with the file's path.</param>
/// <param name="log">Logs where the file is, never its content.</param>
public sealed class SetupCodeFile(IWebHostEnvironment environment, IOptions<SetupOptions> options, ILogger<SetupCodeFile> log)
{
    /// <summary>The path shown to the person setting up, relative to the NestSlate folder, with forward slashes.</summary>
    public string DisplayPath => options.Value.CodeFile.Replace('\\', '/');

    private string FullPath => Path.GetFullPath(Path.Combine(environment.ContentRootPath, options.Value.CodeFile));

    /// <summary>Writes the code (overwriting an old one).</summary>
    /// <param name="code">The setup code of this process.</param>
    public void Write(string code)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FullPath)!);
            File.WriteAllText(FullPath, code + Environment.NewLine);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log.LogWarning(e, "Could not write the setup code file {Path}; the code is only in the log.", FullPath);
        }
    }

    /// <summary>Removes the file, if it exists.</summary>
    public void Delete()
    {
        try
        {
            if (File.Exists(FullPath)) File.Delete(FullPath);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log.LogWarning(e, "Could not delete the setup code file {Path}. Delete it by hand.", FullPath);
        }
    }
}
