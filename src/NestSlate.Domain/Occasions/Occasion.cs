using NestSlate.Domain.Common;

namespace NestSlate.Domain.Occasions;

/// <summary>
/// A day the family looks forward to: a birthday (day and month, the birth year if the family wants the age shown) or
/// a countdown to one date. Screens work out the next time it comes in their own time zone, so nothing needs to run
/// at midnight. Administrators add and remove them.
/// </summary>
public sealed class Occasion : AggregateRoot
{
    /// <summary>Longest name.</summary>
    public const int MaxNameLength = 80;

    /// <summary>For EF Core materialisation only.</summary>
    private Occasion() { }

    /// <summary>Adds an occasion.</summary>
    /// <param name="id">The occasion id (UUIDv7, chosen by the caller).</param>
    /// <param name="familyId">The family.</param>
    /// <param name="kind">Birthday or countdown.</param>
    /// <param name="name">Whose birthday, or what is coming («Emma», «Summer holiday»).</param>
    /// <param name="month">Month, 1–12.</param>
    /// <param name="day">Day of the month.</param>
    /// <param name="year">Birth year (optional) or the countdown's year (required).</param>
    /// <param name="createdBy">Who added it.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    /// <exception cref="DomainException">
    /// <c>occasion.name_required</c>, <c>occasion.name_too_long</c>, <c>occasion.invalid_kind</c> or <c>occasion.invalid_date</c>.
    /// </exception>
    public Occasion(Guid id, Guid familyId, OccasionKind kind, string name, int month, int day, int? year, Guid createdBy, DateTime nowUtc)
    {
        var trimmed = (name ?? "").Trim();
        if (trimmed.Length == 0) throw new DomainException("occasion.name_required");
        if (trimmed.Length > MaxNameLength) throw new DomainException("occasion.name_too_long");
        if (!Enum.IsDefined(kind)) throw new DomainException("occasion.invalid_kind");
        if (!IsValidDate(kind, month, day, year, nowUtc)) throw new DomainException("occasion.invalid_date");
        Id = id;
        FamilyId = familyId;
        Kind = kind;
        Name = trimmed;
        Month = month;
        Day = day;
        Year = year;
        CreatedBy = createdBy;
        CreatedAtUtc = nowUtc;
    }

    /// <summary>The family.</summary>
    public Guid FamilyId { get; private set; }

    /// <summary>Birthday or countdown.</summary>
    public OccasionKind Kind { get; private set; }

    /// <summary>Whose birthday, or what is coming.</summary>
    public string Name { get; private set; } = "";

    /// <summary>Month, 1–12.</summary>
    public int Month { get; private set; }

    /// <summary>Day of the month.</summary>
    public int Day { get; private set; }

    /// <summary>Birth year, or the countdown's year.</summary>
    public int? Year { get; private set; }

    /// <summary>Who added it.</summary>
    public Guid CreatedBy { get; private set; }

    /// <summary>When it was added, in UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>
    /// A birthday is a real day of the year (29 February allowed, shown on the 28th in other years) not born in the
    /// future; a countdown is a real date from a year ago up to ten years ahead.
    /// </summary>
    private static bool IsValidDate(OccasionKind kind, int month, int day, int? year, DateTime nowUtc)
    {
        if (month is < 1 or > 12 || day < 1) return false;
        if (kind == OccasionKind.Countdown)
            return year is { } y && y >= nowUtc.Year - 1 && y <= nowUtc.Year + 10 && day <= DateTime.DaysInMonth(y, month);
        if (year is { } born && (born < 1900 || born > nowUtc.Year || day > DateTime.DaysInMonth(born, month))) return false;
        return day <= DateTime.DaysInMonth(2024, month);
    }
}
