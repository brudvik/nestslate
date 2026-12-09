// NestSlate Workers: fetches data sources in the background and publishes outbox events.
using NestSlate.Application;
using NestSlate.Infrastructure;
using NestSlate.Workers;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<SourceRefreshWorker>();

builder.Build().Run();
