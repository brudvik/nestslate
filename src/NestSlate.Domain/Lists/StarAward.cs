using NestSlate.Domain.Common;

namespace NestSlate.Domain.Lists;

/// <summary>
/// A star a family member earned by finishing a task given to them. Stars are kept apart from the task, so clearing
/// finished tasks does not take them away; un-ticking the task does. Tasks for anyone give no star: the person who
/// ticks them off is often a parent, not the one who did the work.
/// </summary>
public sealed class StarAward : AggregateRoot
{
    private StarAward() { }

    /// <summary>Awards a star for a finished task.</summary>
    /// <param name="familyId">The family.</param>
    /// <param name="memberId">The member the task was given to.</param>
    /// <param name="itemId">The task.</param>
    /// <param name="nowUtc">When it was ticked off.</param>
    public StarAward(Guid familyId, Guid memberId, Guid itemId, DateTime nowUtc)
    {
        FamilyId = familyId;
        MemberId = memberId;
        ItemId = itemId;
        AwardedAtUtc = nowUtc;
    }

    /// <summary>The family.</summary>
    public Guid FamilyId { get; private set; }

    /// <summary>The member who earned it.</summary>
    public Guid MemberId { get; private set; }

    /// <summary>The task it was earned for; the task itself may since have been cleared.</summary>
    public Guid ItemId { get; private set; }

    /// <summary>When it was earned (UTC).</summary>
    public DateTime AwardedAtUtc { get; private set; }

    /// <summary>
    /// When the current week began: Monday at midnight in the family's time zone, as UTC. Stars are counted per week so
    /// every Monday is a fresh start.
    /// </summary>
    /// <param name="nowUtc">The current time.</param>
    /// <param name="timeZone">The family's time zone.</param>
    /// <returns>The start of the week in UTC.</returns>
    public static DateTime WeekStartUtc(DateTime nowUtc, TimeZoneInfo timeZone)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, timeZone).Date;
        var monday = local.AddDays(-(((int)local.DayOfWeek + 6) % 7));
        return TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(monday, DateTimeKind.Unspecified), timeZone);
    }
}
