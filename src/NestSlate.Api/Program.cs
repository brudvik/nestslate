using NestSlate.Api.Admin;
using NestSlate.Api.Auth;
using NestSlate.Api.Hosting;
using NestSlate.Api.Hubs;
using NestSlate.Api.Setup;
using NestSlate.Application;
using NestSlate.Infrastructure;
using NestSlate.Infrastructure.Identity;
using NestSlate.Infrastructure.Persistence;

// NestSlate API: accounts and sign-in, NestSlate Admin, and the DisplayHub for paired displays.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddNestSlateIdentity(builder.Configuration);
builder.Services.AddNestSlateRateLimits();
builder.Services.AddNestSlateReverseProxy(builder.Configuration);
builder.Services.AddSingleton<SetupCodeFile>();
builder.Services.AddScoped<SessionIssuer>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSignalR();
builder.Services.AddOpenApi();

var app = builder.Build();

if (args.Contains(ResetSetupCommand.Verb))
{
    return await ResetSetupCommand.RunAsync(app, confirmed: args.Contains("--yes"));
}

await StartupTasks.RunAsync(app);

if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.UseForwardedHeaders();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", async (NestSlateDbContext db, CancellationToken ct) =>
    Results.Ok(new { status = "ok", mysql = await db.EnsureMySql84Async(ct) }));
app.MapSetupEndpoints();
app.MapSessionEndpoints();
app.MapEmailCodeEndpoints();
app.MapPasskeyEndpoints();
app.MapAccountPasskeyEndpoints();
app.MapEmailAdminEndpoints();
app.MapHub<DisplayHub>("/hubs/display");

await app.RunAsync();
return 0;

/// <summary>Entry point; public so integration tests can host the API with <c>WebApplicationFactory</c>.</summary>
public partial class Program;
