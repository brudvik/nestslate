using Microsoft.EntityFrameworkCore;
using NestSlate.Api.Hubs;
using NestSlate.Application;
using NestSlate.Infrastructure;
using NestSlate.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddSignalR();
builder.Services.AddOpenApi();

var app = builder.Build();

// Refuse to start against anything but MySQL 8.4; migrate automatically only in Development.
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<NestSlateDbContext>();
    var version = await db.EnsureMySql84Async();
    app.Logger.LogInformation("Connected to MySQL {Version}", version);
    if (app.Environment.IsDevelopment())
    {
        await db.Database.MigrateAsync();
    }
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/health", async (NestSlateDbContext db, CancellationToken ct) =>
    Results.Ok(new { status = "ok", mysql = await db.EnsureMySql84Async(ct) }));

app.MapHub<DisplayHub>("/hubs/display");

app.Run();

public partial class Program;
