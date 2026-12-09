using NestSlate.Domain.Common;

namespace NestSlate.Domain.Sources;

/// <summary>
/// A family's link to an ICS calendar: a private calendar or the municipality's waste collection calendar. Private
/// calendar links are as good as passwords, so the link is stored encrypted and never sent back to a browser or a
/// display; only its host is shown. The server fetches it and hands displays the events.
/// </summary>
public sealed class FamilySource : AggregateRoot
{
    /// <summary>Longest name.</summary>
    public const int MaxNameLength = 80;

    /// <summary>For EF Core materialisation only.</summary>
    private FamilySource() { }

    /// <summary>Adds a source.</summary>
    /// <param name="id">The source id (UUIDv7, chosen by the caller).</param>
    /// <param name="familyId">The family.</param>
    /// <param name="kind">Calendar or waste collection.</param>
    /// <param name="name">Name shown in Studio, for example «Family calendar».</param>
    /// <param name="urlProtected">The link, encrypted.</param>
    /// <param name="host">The link's host, shown so people recognise it.</param>
    /// <param name="createdBy">Who added it.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    /// <exception cref="DomainException"><c>source.name_required</c> or <c>source.name_too_long</c>.</exception>
    public FamilySource(Guid id, Guid familyId, SourceKind kind, string name, string urlProtected, string host, Guid createdBy, DateTime nowUtc)
    {
        var trimmed = (name ?? "").Trim();
        if (trimmed.Length == 0) throw new DomainException("source.name_required");
        if (trimmed.Length > MaxNameLength) throw new DomainException("source.name_too_long");
        Id = id;
        FamilyId = familyId;
        Kind = kind;
        Name = trimmed;
        UrlProtected = urlProtected;
        Host = host.Length > 200 ? host[..200] : host;
        CreatedBy = createdBy;
        CreatedAtUtc = nowUtc;
    }

    /// <summary>The family.</summary>
    public Guid FamilyId { get; private set; }

    /// <summary>Calendar or waste collection.</summary>
    public SourceKind Kind { get; private set; }

    /// <summary>Name shown in Studio.</summary>
    public string Name { get; private set; } = "";

    /// <summary>The link, encrypted with Data Protection.</summary>
    public string UrlProtected { get; private set; } = "";

    /// <summary>The link's host, for display.</summary>
    public string Host { get; private set; } = "";

    /// <summary>Who added it.</summary>
    public Guid CreatedBy { get; private set; }

    /// <summary>When it was added, in UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>The snapshot key its data is stored under.</summary>
    public string SnapshotKey => $"source:{Id}";
}
