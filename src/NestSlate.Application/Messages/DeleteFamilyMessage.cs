using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Display;
using NestSlate.Application.Families;

namespace NestSlate.Application.Messages;

/// <summary>The author of a message, or a family administrator, removes it from the screens.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="MessageId">The message.</param>
/// <param name="ActorId">Who removes it.</param>
public sealed record DeleteFamilyMessage(Guid FamilyId, Guid MessageId, Guid ActorId) : ICommand;

/// <summary>Handles <see cref="DeleteFamilyMessage"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="displays">Tells the screens.</param>
internal sealed class DeleteFamilyMessageHandler(INestSlateDb db, IDisplayNotifier displays) : ICommandHandler<DeleteFamilyMessage>
{
    /// <inheritdoc />
    /// <exception cref="NotFoundException"><c>message.not_found</c>.</exception>
    /// <exception cref="AccessDeniedException">Neither the author nor an administrator.</exception>
    public async Task Handle(DeleteFamilyMessage command, CancellationToken ct)
    {
        var family = await db.ForMemberAsync(command.FamilyId, command.ActorId, ct);
        var message = await db.FamilyMessages.SingleOrDefaultAsync(m => m.Id == command.MessageId && m.FamilyId == command.FamilyId, ct)
            ?? throw new NotFoundException("message.not_found");
        if (message.AuthorId != command.ActorId && !family.IsAdmin(command.ActorId)) throw new AccessDeniedException();
        db.FamilyMessages.Remove(message);
        await db.SaveChangesAsync(ct);
        await displays.FamilyContentChangedAsync(db, command.FamilyId, ct);
    }
}
