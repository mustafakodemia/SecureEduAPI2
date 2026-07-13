namespace SecureEduApi.Common.Base;

/// <summary>
/// Marker interface for aggregate roots. Aggregate roots are the only entities
/// that external code (repositories, application services) may reference directly.
/// </summary>
public interface IAggregateRoot
{
}

/// <summary>
/// Marker interface for domain events. Domain events are raised by aggregates and
/// dispatched through the mediator before persistence.
/// </summary>
public interface IDomainEvent
{
    DateTime OccurredOn { get; }
}
