using NestSlate.Domain.Common;

namespace NestSlate.Domain.Families;

/// <summary>
/// A family: the boundary for all family content. Every family-owned table carries <c>FamilyId</c>, and
/// queries are filtered on it, so data can never leak between families.
/// </summary>
public sealed class Family : AggregateRoot
{
    /// <summary>For EF Core materialisation only.</summary>
    private Family() { }

    /// <summary>Creates a family owned by a family administrator.</summary>
    /// <param name="name">Display name, for example «Familien Berg». Trimmed; must not be empty.</param>
    /// <param name="ownerId">The family administrator who created and owns the family.</param>
    /// <param name="timeZone">IANA time zone used for calendars and displays.</param>
    /// <param name="locale">Default language for the family's displays: <c>nb</c> or <c>en</c>.</param>
    public Family(string name, Guid ownerId, string timeZone = "Europe/Oslo", string locale = "nb")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name.Trim();
        OwnerId = ownerId;
        TimeZone = timeZone;
        Locale = locale;
    }

    /// <summary>Display name of the family.</summary>
    public string Name { get; private set; } = "";

    /// <summary>The family administrator who owns the family.</summary>
    public Guid OwnerId { get; private set; }

    /// <summary>IANA time zone, for example <c>Europe/Oslo</c>.</summary>
    public string TimeZone { get; private set; } = "Europe/Oslo";

    /// <summary>Default language for displays: <c>nb</c> or <c>en</c>.</summary>
    public string Locale { get; private set; } = "nb";
}
