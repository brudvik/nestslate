namespace NestSlate.Domain.Sources;

/// <summary>What a family's source feeds.</summary>
public enum SourceKind
{
    /// <summary>A calendar (ICS link) for the calendar widget.</summary>
    Calendar = 1,

    /// <summary>A waste collection calendar (ICS link from the municipality) for the waste widget.</summary>
    Waste = 2,

    /// <summary>A news feed (RSS or Atom): the latest headlines.</summary>
    Feed = 3,
}
