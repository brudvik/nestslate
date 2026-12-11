// NestSlate Workers: fetches data sources in the background and publishes outbox events.
using NestSlate.Application;
using NestSlate.Infrastructure;
using NestSlate.Infrastructure.Identity;
using NestSlate.Sources;
using NestSlate.Workers;

var builder = Host.CreateApplicationBuilder(args);
// As a Windows service or a systemd unit on a server; both do nothing when run from a terminal.
builder.Services.AddWindowsService(o => o.ServiceName = "nestslate-workers");
builder.Services.AddSystemd();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddNestSlateIdentityStores();
// Family links go through the guarded handler; MET is a fixed, trusted address.
builder.Services.AddSingleton(new IcsSource(new HttpClient(SafeHttp.CreateHandler()) { Timeout = TimeSpan.FromSeconds(20) }));
builder.Services.AddSingleton(new FeedSource(new HttpClient(SafeHttp.CreateHandler()) { Timeout = TimeSpan.FromSeconds(20) }));
builder.Services.AddSingleton(new MinRenovasjon(new HttpClient(SafeHttp.CreateHandler()) { Timeout = TimeSpan.FromSeconds(20) }));
builder.Services.AddSingleton(new MetWeatherSource(new HttpClient { Timeout = TimeSpan.FromSeconds(20) }));
builder.Services.AddSingleton(new PowerPriceSource(new HttpClient { Timeout = TimeSpan.FromSeconds(20) }));
builder.Services.AddSingleton(new Entur(new HttpClient { Timeout = TimeSpan.FromSeconds(20) }));
builder.Services.AddSingleton<NestSlate.Application.Abstractions.IDisplayNotifier, NoDisplayNotifier>();
builder.Services.AddSingleton<SourceFetcher>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHostedService<SourceRefreshWorker>();

builder.Build().Run();
