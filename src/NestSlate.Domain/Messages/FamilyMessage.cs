using NestSlate.Domain.Common;

namespace NestSlate.Domain.Messages;

/// <summary>
/// A short message on the family's screens, like a note on the fridge: «Dinner at 5», «Remember gym clothes». Any member
/// posts one in the portal. It may say how long it holds («for 2 hours», «until Friday 18:00»): after that screens
/// show it as passed, and a day later it is gone by itself. Without an end it stays until its author or a family
/// administrator removes it. Screens show the newest.
/// </summary>
public sealed class FamilyMessage : AggregateRoot
{
    /// <summary>Longest message, in characters: a screen is read from across the room.</summary>
    public const int MaxTextLength = 200;

    /// <summary>How long a passed message is still shown, as passed, before it is removed.</summary>
    public static readonly TimeSpan KeptAfterExpiry = TimeSpan.FromDays(1);

    /// <summary>Furthest ahead a message may end.</summary>
    public static readonly TimeSpan LongestExpiry = TimeSpan.FromDays(366);

    /// <summary>For EF Core materialisation only.</summary>
    private FamilyMessage() { }

    /// <summary>Posts a message.</summary>
    /// <param name="id">The message id (UUIDv7, chosen by the caller).</param>
    /// <param name="familyId">The family.</param>
    /// <param name="authorId">Who posts it.</param>
    /// <param name="text">The message.</param>
    /// <param name="expiresAtUtc">When it no longer holds, or <c>null</c> to keep it until removed.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    /// <exception cref="DomainException">
    /// <c>message.text_required</c>, <c>message.text_too_long</c> or <c>message.invalid_expiry</c> (not in the future, or over a year ahead).
    /// </exception>
    public FamilyMessage(Guid id, Guid familyId, Guid authorId, string text, DateTime? expiresAtUtc, DateTime nowUtc)
    {
        var trimmed = (text ?? "").Trim();
        if (trimmed.Length == 0) throw new DomainException("message.text_required");
        if (trimmed.Length > MaxTextLength) throw new DomainException("message.text_too_long");
        if (expiresAtUtc is { } end && (end <= nowUtc || end > nowUtc + LongestExpiry)) throw new DomainException("message.invalid_expiry");
        Id = id;
        FamilyId = familyId;
        AuthorId = authorId;
        Text = trimmed;
        PostedAtUtc = nowUtc;
        ExpiresAtUtc = expiresAtUtc;
    }

    /// <summary>
    /// The webhook that posted it, by its name (such as «Homey»), shown instead of the author; <c>null</c> for a message
    /// a member wrote.
    /// </summary>
    public string? Via { get; private set; }

    /// <summary>Marks the message as posted by a webhook.</summary>
    /// <param name="hookName">The webhook's name.</param>
    /// <returns>The message.</returns>
    public FamilyMessage PostedVia(string hookName)
    {
        Via = hookName;
        return this;
    }

    /// <summary>The family.</summary>
    public Guid FamilyId { get; private set; }

    /// <summary>Who posted it.</summary>
    public Guid AuthorId { get; private set; }

    /// <summary>The message.</summary>
    public string Text { get; private set; } = "";

    /// <summary>When it was posted, in UTC.</summary>
    public DateTime PostedAtUtc { get; private set; }

    /// <summary>When it no longer holds, in UTC, or <c>null</c> to keep it until removed.</summary>
    public DateTime? ExpiresAtUtc { get; private set; }

    /// <summary>The oldest end a message may have and still be kept: earlier ones are removed.</summary>
    /// <param name="nowUtc">The current time in UTC.</param>
    /// <returns>The cut-off.</returns>
    public static DateTime KeepCutoff(DateTime nowUtc) => nowUtc - KeptAfterExpiry;
}
