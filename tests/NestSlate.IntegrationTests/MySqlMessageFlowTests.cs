using System.Text.Json;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Dashboards;
using NestSlate.Application.Display;
using NestSlate.Application.Families;
using NestSlate.Application.Invitations;
using NestSlate.Application.Messages;
using NestSlate.Domain.Common;
using NestSlate.Domain.Families;
using NestSlate.Domain.Invitations;
using static NestSlate.IntegrationTests.ApplicationHost;

namespace NestSlate.IntegrationTests;

/// <summary>Messages through the real handlers on MySQL 8.4: who may post and remove, and what screens get.</summary>
/// <param name="mysql">The shared container.</param>
public sealed class MySqlMessageFlowTests(MySqlFixture mysql) : IClassFixture<MySqlFixture>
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
        await InScopeAsync(p, d => d.Send(new PostFamilyMessage(first, family, " Middag klokka fem ", member)));
        await InScopeAsync(p, d => d.Send(new PostFamilyMessage(second, family, "Husk gymtøy", admin)));
        await Assert.ThrowsAsync<NotFoundException>(() => InScopeAsync(p, d => d.Send(new PostFamilyMessage(Guid.CreateVersion7(), family, "Hei", outsider))));
        await Assert.ThrowsAsync<DomainException>(() => InScopeAsync(p, d => d.Send(new PostFamilyMessage(Guid.CreateVersion7(), family, " ", member))));

        var seenByMember = await InScopeAsync(p, d => d.Query<ListFamilyMessages, IReadOnlyList<FamilyMessageView>>(new ListFamilyMessages(family, member)));
        Assert.Equal(["Husk gymtøy", "Middag klokka fem"], seenByMember.Select(m => m.Text));
        Assert.Equal([false, true], seenByMember.Select(m => m.CanDelete));
        Assert.Equal("Ola Berg", seenByMember[1].AuthorName);

        var widget = new WidgetView(Guid.NewGuid(), "messages", 0, 0, 3, 2, JsonDocument.Parse("{}").RootElement.Clone());
        var data = await InScopeAsync(p, d => d.Query<PreviewWidgetData, IReadOnlyDictionary<Guid, WidgetData>>(new PreviewWidgetData(family, [widget], member)));
        var messages = data[widget.Id].Data!.Value.GetProperty("messages");
        Assert.Equal(("Husk gymtøy", "Kari Berg"), (messages[0].GetProperty("text").GetString(), messages[0].GetProperty("author").GetString()));

        await Assert.ThrowsAsync<AccessDeniedException>(() => InScopeAsync(p, d => d.Send(new DeleteFamilyMessage(family, second, member))));
        await InScopeAsync(p, d => d.Send(new DeleteFamilyMessage(family, second, admin)));
        await InScopeAsync(p, d => d.Send(new DeleteFamilyMessage(family, first, member)));
        Assert.Empty(await InScopeAsync(p, d => d.Query<ListFamilyMessages, IReadOnlyList<FamilyMessageView>>(new ListFamilyMessages(family, admin))));
    }
}
