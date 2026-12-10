using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NestSlate.Infrastructure.Persistence;

namespace NestSlate.Infrastructure.Identity;

/// <summary>
/// Sets up ASP.NET Core Identity for NestSlate: passwordless accounts, passkeys (WebAuthn), a hardened session
/// cookie, Data Protection keys outside the database and the <see cref="AuthClaims.SiteAdminPolicy"/> policy.
/// </summary>
public static class IdentityRegistration
{
    /// <summary>Name of the session cookie. <c>__Host-</c> pins it to this host, HTTPS (or localhost) and path <c>/</c>.</summary>
    public const string SessionCookie = "__Host-nestslate";

    /// <summary>
    /// Sets the Identity store options the database model is built from. A process that uses the database without
    /// Identity (the workers) must call this too, or its model lacks the passkey table and differs from the API's.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddNestSlateIdentityStores(this IServiceCollection services) =>
        services.Configure<IdentityOptions>(o => ConfigureStores(o.Stores));

    private static void ConfigureStores(StoreOptions stores)
    {
        stores.SchemaVersion = IdentitySchemaVersions.Version3; // includes the passkey table
        stores.MaxLengthForKeys = 128; // keeps composite string keys inside MySQL's index limit
    }

    /// <summary>Registers Identity, authentication, authorization and Data Protection.</summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Reads <c>Passkeys:*</c>, <c>Identity:*</c> and <c>Setup:*</c>.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddNestSlateIdentity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddIdentity<NestSlateUser, NestSlateRole>(o =>
            {
                o.User.RequireUniqueEmail = true;
                o.Lockout.MaxFailedAccessAttempts = 5;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                ConfigureStores(o.Stores);
            })
            .AddEntityFrameworkStores<NestSlateDbContext>()
            .AddDefaultTokenProviders();

        services.ConfigureApplicationCookie(o =>
        {
            o.Cookie.Name = SessionCookie;
            o.Cookie.HttpOnly = true;
            o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            o.Cookie.SameSite = SameSiteMode.Strict; // with JSON-only endpoints this stops cross-site requests
            o.ExpireTimeSpan = TimeSpan.FromDays(configuration.GetValue("Identity:SessionDays", 90));
            o.SlidingExpiration = true;
            // An API never redirects to a login page; the Angular app reacts to 401/403.
            o.Events.OnRedirectToLogin = ctx => Status(ctx, StatusCodes.Status401Unauthorized);
            o.Events.OnRedirectToAccessDenied = ctx => Status(ctx, StatusCodes.Status403Forbidden);
        });

        // Passkeys: the relying party is the configured domain; only listed origins may complete a ceremony.
        var origins = configuration.GetSection("Passkeys:AllowedOrigins").Get<string[]>() ?? [];
        services.Configure<IdentityPasskeyOptions>(o =>
        {
            o.ServerDomain = configuration["Passkeys:ServerDomain"];
            o.UserVerificationRequirement = "required";
            o.ResidentKeyRequirement = "required"; // discoverable credentials: sign in without typing an e-mail
            o.ValidateOrigin = ctx => ValueTask.FromResult(!ctx.CrossOrigin && origins.Contains(ctx.Origin, StringComparer.OrdinalIgnoreCase));
        });

        services.AddAuthorizationBuilder()
            .AddPolicy(AuthClaims.SiteAdminPolicy, p => p
                .RequireAuthenticatedUser()
                .RequireRole(PlatformRoles.SiteAdmin)
                .RequireClaim(AuthClaims.Method, AuthClaims.Passkey))
            .AddPolicy(AuthClaims.FamilyAdminPolicy, p => p.RequireAuthenticatedUser().RequireRole(PlatformRoles.FamilyAdmin));

        services.AddSingleton<SetupState>();
        services.Configure<SetupOptions>(configuration.GetSection("Setup"));
        return services;
    }

    private static Task Status(RedirectContext<CookieAuthenticationOptions> ctx, int status)
    {
        ctx.Response.StatusCode = status;
        return Task.CompletedTask;
    }
}
