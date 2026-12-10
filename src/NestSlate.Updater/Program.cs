// NestSlate Updater: a small service beside NestSlate that installs new releases when a site administrator asks.
using NestSlate.Infrastructure;
using NestSlate.Infrastructure.Updates;
using NestSlate.Updater;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService(o => o.ServiceName = "nestslate-updater");
builder.Services.AddSystemd();
var options = builder.Configuration.GetSection("Updater").Get<UpdaterOptions>() ?? new UpdaterOptions();
// The updater shares NestSlate's data folder: database settings, keys and the update hand-over.
builder.Configuration["NestSlate:DataPath"] ??= options.DataPath;
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddSingleton(options);
builder.Services.AddSingleton(PackageSignature.BuiltIn());
builder.Services.AddSingleton<IAppControl>(sp => OperatingSystem.IsWindows() ? new WindowsIisControl(options) : new LinuxSystemdControl(options));
var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
http.DefaultRequestHeaders.UserAgent.ParseAdd("NestSlate-Updater");
builder.Services.AddSingleton(sp => new GitHubReleases(http, options));
builder.Services.AddSingleton<DatabaseBackup>();
builder.Services.AddSingleton(sp => ActivatorUtilities.CreateInstance<UpdateRunner>(sp, new HttpClient { Timeout = TimeSpan.FromSeconds(10) }));
builder.Services.AddHostedService<UpdateWorker>();

builder.Build().Run();
