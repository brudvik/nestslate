using NestSlate.Domain.Common;

namespace NestSlate.Domain.Families;

/// <summary>A family is the boundary for all family content: every family-owned table carries FamilyId.</summary>
public sealed class Family : AggregateRoot
{
    private Family() { }

    public Family(string name, Guid ownerId, string timeZone = "Europe/Oslo", string locale = "nb")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name.Trim();
        OwnerId = ownerId;
        TimeZone = timeZone;
        Locale = locale;
    }

    public string Name { get; private set; } = "";
    public Guid OwnerId { get; private set; }
    public string TimeZone { get; private set; } = "Europe/Oslo";
    public string Locale { get; private set; } = "nb";
}
