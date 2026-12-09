namespace NestSlate.Domain.Common;

/// <summary>Something that happened in the domain. Written to the outbox in the same transaction as the change.</summary>
public interface IDomainEvent
{
    DateTime OccurredAtUtc { get; }
}
