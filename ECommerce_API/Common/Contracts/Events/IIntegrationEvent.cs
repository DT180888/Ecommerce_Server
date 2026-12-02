using MediatR;
using System;

namespace ECommerce_API.Common.Contracts.Events;

/// <summary>
/// Base interface for all domain integration events.
/// Implements MediatR INotification for in-process decoupled dispatching,
/// fully ready to be swapped with Message Broker (RabbitMQ/Kafka) when CRM is extracted.
/// </summary>
public interface IIntegrationEvent : INotification
{
    Guid EventId { get; }
    DateTime OccurredOn { get; }
}

public abstract record IntegrationEvent : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredOn { get; init; } = DateTime.UtcNow;
}

