using Microsoft.AspNetCore.StaticFiles;

namespace NestSlate.Api.Hosting;

/// <summary>
/// In a release, the API also serves the two web apps from <c>wwwroot</c>: the portal at <c>/</c> and NestSlate Display at
/// <c>/display/</c>. One site (one IIS site, or one nginx server block) then runs all of NestSlate, and the apps reach the
/// API on the same address, so no cross-origin setup is needed. In development the apps run under <c>ng serve</c> and
/// there is no <c>wwwroot</c>, so nothing is mapped.
/// </summary>
public static class WebApps
{
    /// <summary>Serves the apps when they are there.</summary>
    /// <param name="app">The application.</param>
    public static void UseNestSlateApps(this WebApplication app)
    {
        var root = app.Environment.WebRootPath;
        if (root is null || !File.Exists(Path.Combine(root, "index.html"))) return;
        app.UseStaticFiles(new StaticFileOptions
        {
            ContentTypeProvider = new FileExtensionContentTypeProvider { Mappings = { [".webmanifest"] = "application/manifest+json" } },
            // Entry points and the service worker's index must never be cached, or a screen keeps an old version;
            // everything else has a hash in its name.
            OnPrepareResponse = c =>
            {
                var name = c.File.Name;
                c.Context.Response.Headers.CacheControl = name is "index.html" or "ngsw.json" or "ngsw-worker.js" or "manifest.webmanifest"
                    ? "no-cache" : "public, max-age=31536000, immutable";
            },
        });
        // Unknown API and hub addresses stay 404 instead of getting the portal's page.
        app.MapFallback("/api/{**rest}", () => Results.NotFound());
        app.MapFallback("/hubs/{**rest}", () => Results.NotFound());
        app.MapFallbackToFile("/display/{**path:nonfile}", "display/index.html");
        app.MapFallbackToFile("{**path:nonfile}", "index.html");
    }
}
