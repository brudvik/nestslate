using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Dashboards;
using NestSlate.Application.Display;
using NestSlate.Application.Families;
using NestSlate.Application.Invitations;
using NestSlate.Application.Messages;
using NestSlate.Application.Occasions;
using NestSlate.Domain.Common;
using NestSlate.Domain.Families;
using NestSlate.Domain.Invitations;
using NestSlate.Domain.Messages;
using NestSlate.Domain.Occasions;
using static NestSlate.IntegrationTests.ApplicationHost;

namespace NestSlate.IntegrationTests;

/// <summary>Messages and occasions through the real handlers on MySQL 8.4: who may write and remove, and what screens get.</summary>
/// <param name="mysql">The shared container.</param>
public sealed class MySqlFamilyContentTests(MySqlFixture mysql) : IClassFixture<MySqlFixture>
{
    /// <summary>A family with an administrator and a member, and someone outside it.</summary>
    internal static async Task<(Guid Family, Guid Admin, Guid Member, Guid Outsider)> FamilyAsync(IServiceProvider p)
    {
        var admin = await AccountAsync(p, "Kari Berg");
        var member = await AccountAsync(p, "Ola Berg");
        var outsider = await AccountAsync(p, "Per Nabo");
        var family = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new CreateFamily(family, "Familien Berg", admin, "nb")));
        var token = SecretToken.New();
        await InScopeAsync(p, d => d.Send(new CreateInvitation(Guid.CreateVersion7(), InvitationPurpose.FamilyMember, family, FamilyRole.Member,
            token, null, null, admin)));
        await InScopeAsync(p, d => d.Send(new AcceptInvitation(token, member)));
        return (family, admin, member, outsider);
    }

    /// <summary>Members post; the author or an administrator removes; outsiders see nothing; the widget gets the newest.</summary>
    [Fact]
    public async Task Members_post_and_remove_messages()
    {
        var p = await StartAsync(mysql);
        var (family, admin, member, outsider) = await FamilyAsync(p);
        var (first, second) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        await InScopeAsync(p, d => d.Send(new PostFamilyMessage(first, family, " Middag klokka fem ", null, member)));
        await InScopeAsync(p, d => d.Send(new PostFamilyMessage(second, family, "Husk gymtøy", DateTime.UtcNow.AddHours(2), admin)));
        await Assert.ThrowsAsync<NotFoundException>(() => InScopeAsync(p, d => d.Send(new PostFamilyMessage(Guid.CreateVersion7(), family, "Hei", null, outsider))));
        await Assert.ThrowsAsync<DomainException>(() => InScopeAsync(p, d => d.Send(new PostFamilyMessage(Guid.CreateVersion7(), family, " ", null, member))));

        var seenByMember = await InScopeAsync(p, d => d.Query<ListFamilyMessages, IReadOnlyList<FamilyMessageView>>(new ListFamilyMessages(family, member)));
        Assert.Equal(["Husk gymtøy", "Middag klokka fem"], seenByMember.Select(m => m.Text));
        Assert.Equal([false, true], seenByMember.Select(m => m.CanDelete));
        Assert.Equal("Ola Berg", seenByMember[1].AuthorName);

        var widget = new WidgetView(Guid.NewGuid(), "messages", 0, 0, 3, 2, JsonDocument.Parse("{}").RootElement.Clone());
        var data = await InScopeAsync(p, d => d.Query<PreviewWidgetData, IReadOnlyDictionary<Guid, WidgetData>>(new PreviewWidgetData(family, [widget], member)));
        var messages = data[widget.Id].Data!.Value.GetProperty("messages");
        Assert.Equal(("Husk gymtøy", "Kari Berg"), (messages[0].GetProperty("text").GetString(), messages[0].GetProperty("author").GetString()));

        Assert.NotNull(seenByMember[0].ExpiresAtUtc);

        // Passed more than a day ago: no longer listed, and cleared out by the next post.
        using (var scope = p.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<INestSlateDb>();
            var then = DateTime.UtcNow.AddDays(-3);
            db.FamilyMessages.Add(new FamilyMessage(Guid.CreateVersion7(), family, admin, "Gammel", then.AddHours(1), then));
            await db.SaveChangesAsync();
        }
        Assert.Equal(2, (await InScopeAsync(p, d => d.Query<ListFamilyMessages, IReadOnlyList<FamilyMessageView>>(new ListFamilyMessages(family, member)))).Count);
        var third = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new PostFamilyMessage(third, family, "Ny", null, member)));
        using (var scope = p.CreateScope())
            Assert.False(scope.ServiceProvider.GetRequiredService<INestSlateDb>().FamilyMessages.Any(m => m.Text == "Gammel"));
        await InScopeAsync(p, d => d.Send(new DeleteFamilyMessage(family, third, member)));

        await Assert.ThrowsAsync<AccessDeniedException>(() => InScopeAsync(p, d => d.Send(new DeleteFamilyMessage(family, second, member))));
        await InScopeAsync(p, d => d.Send(new DeleteFamilyMessage(family, second, admin)));
        await InScopeAsync(p, d => d.Send(new DeleteFamilyMessage(family, first, member)));
        Assert.Empty(await InScopeAsync(p, d => d.Query<ListFamilyMessages, IReadOnlyList<FamilyMessageView>>(new ListFamilyMessages(family, admin))));
    }

    /// <summary>Administrators add and remove occasions; members only read them; the widget gets them all.</summary>
    [Fact]
    public async Task Administrators_keep_the_occasions()
    {
        var p = await StartAsync(mysql);
        var (family, admin, member, _) = await FamilyAsync(p);
        var emma = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new AddOccasion(emma, family, OccasionKind.Birthday, "Emma", 12, 13, 2016, admin)));
        await InScopeAsync(p, d => d.Send(new AddOccasion(Guid.CreateVersion7(), family, OccasionKind.Countdown, "Sommerferie", 6, 20, 2027, admin)));
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            InScopeAsync(p, d => d.Send(new AddOccasion(Guid.CreateVersion7(), family, OccasionKind.Birthday, "Ola", 1, 5, null, member))));

        var listed = await InScopeAsync(p, d => d.Query<ListOccasions, IReadOnlyList<OccasionView>>(new ListOccasions(family, member)));
        Assert.Equal(["Sommerferie", "Emma"], listed.Select(o => o.Name));

        var widget = new WidgetView(Guid.NewGuid(), "occasions", 0, 0, 3, 2, JsonDocument.Parse("{}").RootElement.Clone());
        var data = await InScopeAsync(p, d => d.Query<PreviewWidgetData, IReadOnlyDictionary<Guid, WidgetData>>(new PreviewWidgetData(family, [widget], member)));
        var first = data[widget.Id].Data!.Value.GetProperty("occasions")[1];
        Assert.Equal(("birthday", 2016), (first.GetProperty("kind").GetString(), first.GetProperty("year").GetInt32()));

        await Assert.ThrowsAsync<AccessDeniedException>(() => InScopeAsync(p, d => d.Send(new DeleteOccasion(family, emma, member))));
        await InScopeAsync(p, d => d.Send(new DeleteOccasion(family, emma, admin)));
        Assert.Single(await InScopeAsync(p, d => d.Query<ListOccasions, IReadOnlyList<OccasionView>>(new ListOccasions(family, admin))));
    }
}
