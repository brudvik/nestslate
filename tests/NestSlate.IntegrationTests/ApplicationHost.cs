using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NestSlate.Application;
using NestSlate.Application.Abstractions;
using NestSlate.Infrastructure;
using NestSlate.Infrastructure.Identity;
using NestSlate.Infrastructure.Persistence;

namespace NestSlate.IntegrationTests;

/// <summary>Remembers what displays would have been told, instead of SignalR.</summary>
public sealed class RecordingDisplayNotifier : IDisplayNotifier
{
    /// <summary>Messages sent, as <c>paired:{sessionId}</c>, <c>board:{deviceId}</c> or <c>revoked:{deviceId}</c>.</summary>
    public List<string> Sent { get; } = [];

    /// <inheritdoc />
    public Task PairedAsync(Guid sessionId, CancellationToken ct) { lock (Sent) Sent.Add($"paired:{sessionId}"); return Task.CompletedTask; }

    /// <inheritdoc />
    public Task BoardChangedAsync(IReadOnlyCollection<Guid> deviceIds, CancellationToken ct)
    {
        lock (Sent) Sent.AddRange(deviceIds.Select(id => $"board:{id}"));
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task RevokedAsync(Guid deviceId, CancellationToken ct) { lock (Sent) Sent.Add($"revoked:{deviceId}"); return Task.CompletedTask; }
}

/// <summary>
/// The application and infrastructure on a real (empty) host, like the API's, against the test MySQL: every query goes
/// through the real provider. Displays are told through <see cref="RecordingDisplayNotifier"/>.
/// </summary>
public static class ApplicationHost
{
    /// <summary>Builds the services and migrates the database.</summary>
    /// <param name="mysql">The shared container.</param>
    /// <param name="replace">Registers stand-ins last, so they win over the real services.</param>
    /// <returns>The root service provider.</returns>
    public static async Task<IServiceProvider> StartAsync(MySqlFixture mysql, Action<IServiceCollection>? replace = null)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = "Production" });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:NestSlate"] = mysql.ConnectionString });
        builder.Services.AddLogging();
        builder.Services.AddApplication();
        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.AddNestSlateIdentity(builder.Configuration);
        builder.Services.AddSingleton<RecordingDisplayNotifier>();
        builder.Services.AddSingleton<IDisplayNotifier>(sp => sp.GetRequiredService<RecordingDisplayNotifier>());
        replace?.Invoke(builder.Services);
        var provider = builder.Build().Services;
        await using var scope = provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<NestSlateDbContext>().Database.MigrateAsync();
        await SiteAdminReset.EnsureRolesAsync(scope.ServiceProvider.GetRequiredService<RoleManager<NestSlateRole>>());
        return provider;
    }

    /// <summary>Creates an account.</summary>
    /// <param name="provider">The services.</param>
    /// <param name="name">Display name.</param>
    /// <returns>The account id.</returns>
    public static async Task<Guid> AccountAsync(IServiceProvider provider, string name)
    {
        await using var scope = provider.CreateAsyncScope();
        var user = new NestSlateUser { UserName = $"{Guid.NewGuid():N}@test.no", Email = $"{Guid.NewGuid():N}@test.no", DisplayName = name };
        Assert.True((await scope.ServiceProvider.GetRequiredService<UserManager<NestSlateUser>>().CreateAsync(user)).Succeeded);
        return user.Id;
    }

    /// <summary>Runs work in its own scope, like one request.</summary>
    /// <typeparam name="T">The result.</typeparam>
    /// <param name="provider">The services.</param>
    /// <param name="work">What to do with the dispatcher.</param>
    /// <returns>The result.</returns>
    public static async Task<T> InScopeAsync<T>(IServiceProvider provider, Func<IDispatcher, Task<T>> work)
    {
        await using var scope = provider.CreateAsyncScope();
        return await work(scope.ServiceProvider.GetRequiredService<IDispatcher>());
    }

    /// <summary>Runs work in its own scope, like one request.</summary>
    /// <param name="provider">The services.</param>
    /// <param name="work">What to do with the dispatcher.</param>
    /// <returns>A task.</returns>
    public static Task InScopeAsync(IServiceProvider provider, Func<IDispatcher, Task> work) =>
        InScopeAsync(provider, async d => { await work(d); return 0; });
}
