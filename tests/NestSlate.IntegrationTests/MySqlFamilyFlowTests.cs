using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NestSlate.Application;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;
using NestSlate.Application.Invitations;
using NestSlate.Domain.Common;
using NestSlate.Domain.Families;
using NestSlate.Domain.Invitations;
using NestSlate.Infrastructure;
using NestSlate.Infrastructure.Identity;
using NestSlate.Infrastructure.Persistence;

namespace NestSlate.IntegrationTests;

/// <summary>
/// Families and invitations through the real handlers on MySQL 8.4, so every query is translated by the actual
/// provider (joins, byte-array lookups, counts): create, invite, accept, list, and the access rules.
/// </summary>
/// <param name="mysql">The shared container.</param>
public sealed class MySqlFamilyFlowTests(MySqlFixture mysql) : IClassFixture<MySqlFixture>
{
    private async Task<IServiceProvider> ServicesAsync()
    {
        // A real (empty) host, like the API's, so every service the infrastructure expects is there.
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = "Production" });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:NestSlate"] = mysql.ConnectionString });
        builder.Services.AddLogging();
        builder.Services.AddApplication();
        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.AddNestSlateIdentity(builder.Configuration);
        var provider = builder.Build().Services;
        await using var scope = provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<NestSlateDbContext>().Database.MigrateAsync();
        await SiteAdminReset.EnsureRolesAsync(scope.ServiceProvider.GetRequiredService<RoleManager<NestSlateRole>>());
        return provider;
    }

    private static async Task<Guid> AccountAsync(IServiceProvider provider, string name)
    {
        await using var scope = provider.CreateAsyncScope();
        var user = new NestSlateUser { UserName = $"{Guid.NewGuid():N}@test.no", Email = $"{Guid.NewGuid():N}@test.no", DisplayName = name };
        Assert.True((await scope.ServiceProvider.GetRequiredService<UserManager<NestSlateUser>>().CreateAsync(user)).Succeeded);
        return user.Id;
    }

    private static async Task<T> InScopeAsync<T>(IServiceProvider provider, Func<IDispatcher, Task<T>> work)
    {
        await using var scope = provider.CreateAsyncScope();
        return await work(scope.ServiceProvider.GetRequiredService<IDispatcher>());
    }

    private static Task InScopeAsync(IServiceProvider provider, Func<IDispatcher, Task> work) =>
        InScopeAsync(provider, async d => { await work(d); return 0; });

    /// <summary>The whole way: a family administrator invites, the invitee accepts, both see the family.</summary>
    [Fact]
    public async Task Invite_accept_and_list()
    {
        var provider = await ServicesAsync();
        var kari = await AccountAsync(provider, "Kari Berg");
        var ola = await AccountAsync(provider, "Ola Berg");
        var familyId = Guid.CreateVersion7();
        await InScopeAsync(provider, d => d.Send(new CreateFamily(familyId, "Familien Berg", kari, "nb")));

        var token = InvitationToken.New();
        await InScopeAsync(provider, d => d.Send(new CreateInvitation(Guid.CreateVersion7(), InvitationPurpose.FamilyMember, familyId,
            FamilyRole.Member, token, null, null, kari)));

        var preview = await InScopeAsync(provider, d => d.Query<GetInvitation, InvitationPreview?>(new GetInvitation(token)));
        Assert.Equal("Familien Berg", preview!.FamilyName);
        Assert.Equal("Kari Berg", preview.InvitedBy);
        Assert.Null(preview.Problem);

        await InScopeAsync(provider, d => d.Send(new AcceptInvitation(token, ola)));

        var mine = await InScopeAsync(provider, d => d.Query<ListMyFamilies, IReadOnlyList<FamilySummary>>(new ListMyFamilies(ola)));
        Assert.Equal(new FamilySummary(familyId, "Familien Berg", FamilyRole.Member, 2), Assert.Single(mine));

        var details = await InScopeAsync(provider, d => d.Query<GetFamily, FamilyDetails>(new GetFamily(familyId, kari)));
        Assert.Equal(["Kari Berg", "Ola Berg"], details.Members.Select(m => m.DisplayName));
        Assert.Empty(details.Invitations);

        var again = await InScopeAsync(provider, d => d.Query<GetInvitation, InvitationPreview?>(new GetInvitation(token)));
        Assert.Equal("invitation.used", again!.Problem);
    }

    /// <summary>Outsiders get «not found», members may not invite, and the last administrator stays.</summary>
    [Fact]
    public async Task Access_rules_hold()
    {
        var provider = await ServicesAsync();
        var kari = await AccountAsync(provider, "Kari");
        var ola = await AccountAsync(provider, "Ola");
        var stranger = await AccountAsync(provider, "Fremmed");
        var familyId = Guid.CreateVersion7();
        await InScopeAsync(provider, d => d.Send(new CreateFamily(familyId, "Familien", kari, "nb")));
        var token = InvitationToken.New();
        await InScopeAsync(provider, d => d.Send(new CreateInvitation(Guid.CreateVersion7(), InvitationPurpose.FamilyMember, familyId,
            FamilyRole.Member, token, null, null, kari)));
        await InScopeAsync(provider, d => d.Send(new AcceptInvitation(token, ola)));

        await Assert.ThrowsAsync<NotFoundException>(() => InScopeAsync(provider, d => d.Query<GetFamily, FamilyDetails>(new GetFamily(familyId, stranger))));
        await Assert.ThrowsAsync<AccessDeniedException>(() => InScopeAsync(provider, d => d.Send(new CreateInvitation(Guid.CreateVersion7(),
            InvitationPurpose.FamilyMember, familyId, FamilyRole.Member, InvitationToken.New(), null, null, ola))));
        var rule = await Assert.ThrowsAsync<DomainException>(() => InScopeAsync(provider, d => d.Send(new RemoveMember(familyId, kari, kari))));
        Assert.Equal("family.last_admin", rule.Code);

        await InScopeAsync(provider, d => d.Send(new RemoveMember(familyId, ola, ola))); // anyone may leave
        Assert.Empty(await InScopeAsync(provider, d => d.Query<ListMyFamilies, IReadOnlyList<FamilySummary>>(new ListMyFamilies(ola))));
    }

    /// <summary>Family administrator invitations are listed for the site administrator and can be revoked.</summary>
    [Fact]
    public async Task Administrator_invitations_are_listed_and_revoked()
    {
        var provider = await ServicesAsync();
        var admin = await AccountAsync(provider, "Site admin");
        var id = Guid.CreateVersion7();
        await InScopeAsync(provider, d => d.Send(new CreateInvitation(id, InvitationPurpose.FamilyAdministrator, null, FamilyRole.Admin,
            InvitationToken.New(), "ny@berg.no", null, admin)));

        var overview = await InScopeAsync(provider, d => d.Query<ListFamilyAdministrators, FamilyAdministratorOverview>(new ListFamilyAdministrators()));
        Assert.Contains(overview.Invitations, i => i.Id == id && i.Email == "ny@berg.no");

        await Assert.ThrowsAsync<NotFoundException>(() => InScopeAsync(provider, d => d.Send(new RevokeInvitation(id, admin, AsSiteAdmin: false))));
        await InScopeAsync(provider, d => d.Send(new RevokeInvitation(id, admin, AsSiteAdmin: true)));
        overview = await InScopeAsync(provider, d => d.Query<ListFamilyAdministrators, FamilyAdministratorOverview>(new ListFamilyAdministrators()));
        Assert.DoesNotContain(overview.Invitations, i => i.Id == id);
    }
}
