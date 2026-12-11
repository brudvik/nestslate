using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Display;
using NestSlate.Domain.Common;
using NestSlate.Domain.Messages;

namespace NestSlate.Application.Messages;

/// <summary>
/// A webhook posts a message: it shows on the family's screens at once, under the webhook's name, and goes away after
/// <c>Minutes</c> (one hour unless told). The same text from the same webhook replaces the one still
/// showing, so a flow that fires twice does not fill the board.
/// </summary>
/// <param name="Token">The webhook's token.</param>
/// <param name="Text">The message.</param>
/// <param name="Minutes">How long it shows, 1 minute to 7 days; <c>null</c> for an hour.</param>
public sealed record PostHookMessage(string? Token, string Text, int? Minutes) : ICommand;

internal sealed class PostHookMessageHandler(INestSlateDb db, IClock clock, IDisplayNotifier displays) : ICommandHandler<PostHookMessage>
{
    /// <summary>How long a message shows unless the caller says.</summary>
    private const int DefaultMinutes = 60;

    /// <summary>The longest a webhook message shows.</summary>
    private const int MaxMinutes = 7 * 24 * 60;

    public async Task Handle(PostHookMessage command, CancellationToken ct)
    {
        if (!SecretToken.IsWellFormed(command.Token)) throw new AccessDeniedException();
        var hash = SecretToken.Hash(command.Token!);
        var hook = await db.MessageHooks.SingleOrDefaultAsync(h => h.TokenHash == hash, ct) ?? throw new AccessDeniedException();
        var minutes = command.Minutes ?? DefaultMinutes;
        if (minutes is < 1 or > MaxMinutes) throw new DomainException("message.invalid_expiry");
        var now = clock.UtcNow;
        var text = (command.Text ?? "").Trim();
        await db.FamilyMessages.Where(m => m.FamilyId == hook.FamilyId && m.Via == hook.Name && m.Text == text && m.ExpiresAtUtc > now)
            .ExecuteDeleteAsync(ct);
        db.FamilyMessages.Add(new FamilyMessage(Guid.CreateVersion7(), hook.FamilyId, hook.CreatedBy, text, now.AddMinutes(minutes), now).PostedVia(hook.Name));
        hook.Used(now);
        await db.SaveChangesAsync(ct);
        await displays.FamilyContentChangedAsync(db, hook.FamilyId, ct);
    }
}
