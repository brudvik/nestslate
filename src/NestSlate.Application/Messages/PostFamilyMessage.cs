using NestSlate.Application.Abstractions;
using NestSlate.Application.Display;
using NestSlate.Application.Families;
using NestSlate.Domain.Messages;

namespace NestSlate.Application.Messages;

/// <summary>A family member posts a message to the family's screens.</summary>
/// <param name="MessageId">The new message (UUIDv7).</param>
/// <param name="FamilyId">The family.</param>
/// <param name="Text">The message.</param>
/// <param name="ActorId">Who posts it.</param>
public sealed record PostFamilyMessage(Guid MessageId, Guid FamilyId, string Text, Guid ActorId) : ICommand;

/// <summary>Handles <see cref="PostFamilyMessage"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="clock">The current time.</param>
/// <param name="displays">Tells the screens.</param>
internal sealed class PostFamilyMessageHandler(INestSlateDb db, IClock clock, IDisplayNotifier displays) : ICommandHandler<PostFamilyMessage>
{
    /// <inheritdoc />
    public async Task Handle(PostFamilyMessage command, CancellationToken ct)
    {
        await db.ForMemberAsync(command.FamilyId, command.ActorId, ct);
        db.FamilyMessages.Add(new FamilyMessage(command.MessageId, command.FamilyId, command.ActorId, command.Text, clock.UtcNow));
        await db.SaveChangesAsync(ct);
        await displays.FamilyContentChangedAsync(db, command.FamilyId, ct);
    }
}
