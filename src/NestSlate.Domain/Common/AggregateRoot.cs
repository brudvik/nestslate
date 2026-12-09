namespace NestSlate.Domain.Common;

/// <summary>
/// Base class for aggregates: the consistency boundary that commands load, change and save as one unit.
/// Collects the domain events raised by the change until the unit of work writes them to the outbox.
/// </summary>
public abstract class AggregateRoot
{
    private readonly List<IDomainEvent> _events = [];

    /// <summary>UUIDv7: time-ordered, so new rows land at the end of the primary key index.</summary>
    public Guid Id { get; protected init; } = Guid.CreateVersion7();

    /// <summary>Events raised since the aggregate was loaded or since <see cref="ClearDomainEvents"/>.</summary>
    public IReadOnlyList<IDomainEvent> DomainEvents => _events;

    /// <summary>Records a domain event to be published after the change is saved.</summary>
    /// <param name="domainEvent">The event describing what happened.</param>
    protected void Raise(IDomainEvent domainEvent) => _events.Add(domainEvent);

    /// <summary>Forgets the collected events; called once they are written to the outbox.</summary>
    public void ClearDomainEvents() => _events.Clear();
}
