namespace NestSlate.Domain.Common;

/// <summary>
/// Something that happened in the domain, raised by an aggregate when its state changes.
/// Domain events are written to the outbox in the same transaction as the change and published afterwards,
/// so a crash between commit and publish never loses one.
/// </summary>
public interface IDomainEvent
{
    /// <summary>When the change happened, in UTC.</summary>
    DateTime OccurredAtUtc { get; }
}
