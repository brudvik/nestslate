using NestSlate.Domain.Common;

namespace NestSlate.Domain.Meals;

/// <summary>
/// The dinner a family plans for one day («Taco», «Fiskegrateng»): one per family and date, written by any member in the
/// portal and shown on the screens' weekly menu. A day without a dinner has no row.
/// </summary>
public sealed class Meal : AggregateRoot
{
    /// <summary>The longest text.</summary>
    public const int MaxTextLength = 100;

    /// <summary>How far ahead a dinner can be planned.</summary>
    public const int MaxDaysAhead = 366;

    /// <summary>Dinners older than this are removed when the family next plans one.</summary>
    public const int KeptDays = 60;

    private Meal() { }

    /// <summary>Plans a dinner.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="familyId">The family.</param>
    /// <param name="date">The day.</param>
    /// <param name="text">The dinner.</param>
    /// <param name="actorId">The member.</param>
    /// <param name="nowUtc">The current time.</param>
    public Meal(Guid id, Guid familyId, DateOnly date, string text, Guid actorId, DateTime nowUtc)
    {
        Id = id;
        FamilyId = familyId;
        Date = date;
        Change(text, actorId, nowUtc);
    }

    /// <summary>The family.</summary>
    public Guid FamilyId { get; private set; }

    /// <summary>The day.</summary>
    public DateOnly Date { get; private set; }

    /// <summary>The dinner.</summary>
    public string Text { get; private set; } = "";

    /// <summary>Who wrote it last.</summary>
    public Guid UpdatedBy { get; private set; }

    /// <summary>When it was written last (UTC).</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Changes the dinner.</summary>
    /// <param name="text">The new text; not empty (an empty day is removed instead).</param>
    /// <param name="actorId">The member.</param>
    /// <param name="nowUtc">The current time.</param>
    public void Change(string text, Guid actorId, DateTime nowUtc)
    {
        var trimmed = (text ?? "").Trim();
        if (trimmed.Length == 0) throw new DomainException("meal.text_required");
        if (trimmed.Length > MaxTextLength) throw new DomainException("meal.text_too_long");
        Text = trimmed;
        UpdatedBy = actorId;
        UpdatedAtUtc = nowUtc;
    }

    /// <summary>Whether a day can be planned: from <see cref="KeptDays"/> back to <see cref="MaxDaysAhead"/> ahead.</summary>
    /// <param name="date">The day.</param>
    /// <param name="nowUtc">The current time.</param>
    /// <returns><c>true</c> when within the window.</returns>
    public static bool InWindow(DateOnly date, DateTime nowUtc)
    {
        var today = DateOnly.FromDateTime(nowUtc);
        return date >= today.AddDays(-KeptDays) && date <= today.AddDays(MaxDaysAhead);
    }
}
