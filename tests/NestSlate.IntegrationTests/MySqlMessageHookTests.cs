using NestSlate.Application.Abstractions;

using NestSlate.Application.Messages;
using NestSlate.Domain.Common;
using static NestSlate.IntegrationTests.ApplicationHost;

namespace NestSlate.IntegrationTests;

/// <summary>
/// Webhooks: only administrators make them, the token alone posts, messages show under the hook's name and replace
/// the same text still showing, and a removed hook stops working.
/// </summary>
/// <param name="mysql">The shared container.</param>
public sealed class MySqlMessageHookTests(MySqlFixture mysql) : IClassFixture<MySqlFixture>
{
    [Fact]
    public async Task A_hook_posts_under_its_name_until_removed()
    {
        var p = await StartAsync(mysql);
        var (family, admin, member, _) = await MySqlFamilyContentTests.FamilyAsync(p);
        var (hook, token) = (Guid.CreateVersion7(), SecretToken.New());
        await Assert.ThrowsAsync<AccessDeniedException>(() => InScopeAsync(p, d => d.Send(new CreateMessageHook(hook, family, "Homey", token, member))));
        await InScopeAsync(p, d => d.Send(new CreateMessageHook(hook, family, "Homey", token, admin)));

        await Assert.ThrowsAsync<AccessDeniedException>(() => InScopeAsync(p, d => d.Send(new PostHookMessage(SecretToken.New(), "Hei", null))));
        await Assert.ThrowsAsync<AccessDeniedException>(() => InScopeAsync(p, d => d.Send(new PostHookMessage("kort", "Hei", null))));
        var tooLong = await Assert.ThrowsAsync<DomainException>(() => InScopeAsync(p, d => d.Send(new PostHookMessage(token, "Hei", 8 * 24 * 60))));
        Assert.Equal("message.invalid_expiry", tooLong.Code);

        await InScopeAsync(p, d => d.Send(new PostHookMessage(token, "Vaskemaskinen er ferdig", 30)));
        await InScopeAsync(p, d => d.Send(new PostHookMessage(token, "Vaskemaskinen er ferdig", 30)));
        await InScopeAsync(p, d => d.Send(new PostHookMessage(token, "Noen ringer på", null)));
        var messages = await InScopeAsync(p, d => d.Query<ListFamilyMessages, IReadOnlyList<FamilyMessageView>>(new ListFamilyMessages(family, member)));
        Assert.Equal(["Noen ringer på", "Vaskemaskinen er ferdig"], messages.Select(m => m.Text));
        Assert.All(messages, m => Assert.Equal("Homey", m.AuthorName));
        Assert.False(messages[0].CanDelete);

        var listed = Assert.Single(await InScopeAsync(p, d => d.Query<ListMessageHooks, IReadOnlyList<MessageHookView>>(new ListMessageHooks(family, admin))));
        Assert.NotNull(listed.LastUsedAtUtc);
        await InScopeAsync(p, d => d.Send(new DeleteMessageHook(family, hook, admin)));
        await Assert.ThrowsAsync<AccessDeniedException>(() => InScopeAsync(p, d => d.Send(new PostHookMessage(token, "Hei", null))));
    }
}
