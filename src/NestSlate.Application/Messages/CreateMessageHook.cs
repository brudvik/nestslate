using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;
using NestSlate.Domain.Common;
using NestSlate.Domain.Messages;

namespace NestSlate.Application.Messages;

/// <summary>
/// Makes a webhook that posts messages to the family's screens. Family administrators only. The caller makes the token
/// (<see cref="SecretToken.New"/>) and shows it once; only its hash is stored.
/// </summary>
/// <param name="HookId">The new webhook's id.</param>
/// <param name="FamilyId">The family.</param>
/// <param name="Name">Shown as the author of its messages.</param>
/// <param name="Token">The token.</param>
/// <param name="ActorId">The administrator.</param>
public sealed record CreateMessageHook(Guid HookId, Guid FamilyId, string Name, string Token, Guid ActorId) : ICommand;

internal sealed class CreateMessageHookHandler(INestSlateDb db, IClock clock) : ICommandHandler<CreateMessageHook>
{
    public async Task Handle(CreateMessageHook command, CancellationToken ct)
    {
        await db.ForAdminAsync(command.FamilyId, command.ActorId, ct);
        if (await db.MessageHooks.CountAsync(h => h.FamilyId == command.FamilyId, ct) >= MessageHook.MaxPerFamily)
            throw new DomainException("hook.too_many");
        if (!SecretToken.IsWellFormed(command.Token)) throw new DomainException("hook.invalid_token");
        db.MessageHooks.Add(new MessageHook(command.HookId, command.FamilyId, command.Name, SecretToken.Hash(command.Token), command.ActorId, clock.UtcNow));
        await db.SaveChangesAsync(ct);
    }
}
