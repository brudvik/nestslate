using NestSlate.Api.Admin;
using NestSlate.Api.Auth;
using NestSlate.Api.Connect;
using NestSlate.Api.Dashboards;
using NestSlate.Api.Devices;
using NestSlate.Api.Display;
using NestSlate.Api.Hosting;
using NestSlate.Api.Families;
using NestSlate.Api.Hubs;
using NestSlate.Api.Invitations;
using NestSlate.Api.Photos;
using NestSlate.Api.SmartHome;
using NestSlate.Api.Meals;
using NestSlate.Api.Messages;
using NestSlate.Api.Lists;
using NestSlate.Api.Occasions;
using NestSlate.Api.Setup;
using NestSlate.Api.Sources;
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
builder.Services.AddSingleton<NestSlate.Api.Invitations.InvitationLinks>();
builder.Services.AddScoped<NestSlate.Api.Connect.NewScreenAlert>();
builder.Services.AddScoped<SessionIssuer>();
builder.Services.AddSingleton(TimeProvider.System);
// Enums travel as names ("Admin", "Paired"), which the Angular apps compare against and send back.
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.AddSignalR();
builder.Services.AddSingleton<DisplayConnections>();
builder.Services.AddSingleton(new NestSlate.Sources.PlaceSearch(new HttpClient { Timeout = TimeSpan.FromSeconds(8) }));
builder.Services.AddSingleton(new NestSlate.Sources.Entur(new HttpClient { Timeout = TimeSpan.FromSeconds(8) }));
builder.Services.AddSingleton(new NestSlate.Sources.AddressSearch(new HttpClient { Timeout = TimeSpan.FromSeconds(8) }));
builder.Services.AddSingleton<NestSlate.Application.Abstractions.IDisplayNotifier, DisplayNotifier>();
builder.Services.AddOpenApi();

var app = builder.Build();

if (args.Contains(ResetSetupCommand.Verb))
{
    return await ResetSetupCommand.RunAsync(app, confirmed: args.Contains("--yes"), database: args.Contains("--database"));
}

await StartupTasks.RunAsync(app);

if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.UseForwardedHeaders();
app.UseDatabaseErrors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseApplicationErrors();
app.UseNestSlateApps();

app.MapGet("/health", async (DatabaseConnection connection, IServiceProvider services, CancellationToken ct) =>
    connection.HasSettings
        ? Results.Ok(new { status = "ok", mysql = await services.GetRequiredService<NestSlateDbContext>().EnsureMySql84Async(ct) })
        : Results.Ok(new { status = "setup", mysql = (string?)null }));
app.MapSetupEndpoints();
app.MapDatabaseSetupEndpoints();
app.MapSessionEndpoints();
app.MapEmailCodeEndpoints();
app.MapPasskeyEndpoints();
app.MapAccountPasskeyEndpoints();
app.MapEmailAdminEndpoints();
app.MapFamilyAdminEndpoints();
app.MapFamilyEndpoints();
app.MapInvitationEndpoints();
app.MapConnectEndpoints();
app.MapDisplayEndpoints();
app.MapDeviceEndpoints();
app.MapDashboardEndpoints();
app.MapSourceAdminEndpoints();
app.MapSystemAdminEndpoints();
app.MapUpdateAdminEndpoints();
app.MapSourceEndpoints();
app.MapMessageEndpoints();
app.MapPhotoEndpoints();
app.MapSmartHomeEndpoints();
app.MapHomeyLoginEndpoints();
app.MapHookEndpoints();
app.MapMealEndpoints();
app.MapOccasionEndpoints();
app.MapListEndpoints();
app.MapHub<DisplayHub>("/hubs/display");

await app.RunAsync();
return 0;

/// <summary>Entry point; public so integration tests can host the API with <c>WebApplicationFactory</c>.</summary>
public partial class Program;
