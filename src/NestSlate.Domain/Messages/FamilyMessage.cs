using NestSlate.Domain.Common;

namespace NestSlate.Domain.Messages;

/// <summary>
/// A short message on the family's screens, like a note on the fridge: «Dinner at 5», «Remember gym clothes». Any member
/// posts one in the portal; it stays until its author or a family administrator removes it. Screens show the newest.
/// </summary>
public sealed class FamilyMessage : AggregateRoot
{
    /// <summary>Longest message, in characters: a screen is read from across the room.</summary>
    public const int MaxTextLength = 200;

    /// <summary>For EF Core materialisation only.</summary>
    private FamilyMessage() { }

    /// <summary>Posts a message.</summary>
    /// <param name="id">The message id (UUIDv7, chosen by the caller).</param>
    /// <param name="familyId">The family.</param>
    /// <param name="authorId">Who posts it.</param>
    /// <param name="text">The message.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    /// <exception cref="DomainException"><c>message.text_required</c> or <c>message.text_too_long</c>.</exception>
    public FamilyMessage(Guid id, Guid familyId, Guid authorId, string text, DateTime nowUtc)
    {
        var trimmed = (text ?? "").Trim();
        if (trimmed.Length == 0) throw new DomainException("message.text_required");
        if (trimmed.Length > MaxTextLength) throw new DomainException("message.text_too_long");
        Id = id;
        FamilyId = familyId;
        AuthorId = authorId;
        Text = trimmed;
        PostedAtUtc = nowUtc;
    }

    /// <summary>The family.</summary>
    public Guid FamilyId { get; private set; }

    /// <summary>Who posted it.</summary>
    public Guid AuthorId { get; private set; }

    /// <summary>The message.</summary>
    public string Text { get; private set; } = "";

    /// <summary>When it was posted, in UTC.</summary>
    public DateTime PostedAtUtc { get; private set; }
}
