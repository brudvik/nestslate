using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;

namespace NestSlate.Application.Messages;

/// <summary>Removes a webhook; its address stops working at once. Family administrators only.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="HookId">The webhook.</param>
/// <param name="ActorId">The administrator.</param>
public sealed record DeleteMessageHook(Guid FamilyId, Guid HookId, Guid ActorId) : ICommand;

internal sealed class DeleteMessageHookHandler(INestSlateDb db) : ICommandHandler<DeleteMessageHook>
{
    public async Task Handle(DeleteMessageHook command, CancellationToken ct)
    {
        await db.ForAdminAsync(command.FamilyId, command.ActorId, ct);
        if (await db.MessageHooks.Where(h => h.Id == command.HookId && h.FamilyId == command.FamilyId).ExecuteDeleteAsync(ct) == 0)
            throw new NotFoundException("hook.not_found");
    }
}
