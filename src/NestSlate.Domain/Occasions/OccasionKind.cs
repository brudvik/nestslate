namespace NestSlate.Domain.Occasions;

/// <summary>What kind of day an occasion is.</summary>
public enum OccasionKind
{
    /// <summary>Comes back every year on the same day and month; with a birth year, the screen shows the age.</summary>
    Birthday = 0,

    /// <summary>One date the family counts down to (holiday, trip); gone from screens once it has passed.</summary>
    Countdown = 1,
}
