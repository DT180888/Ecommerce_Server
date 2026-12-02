using System;

namespace ECommerce_API.Common.Contracts.Events;

/// <summary>
/// Published when an order status changes (e.g. Pending -> Paid, Processing -> Shipped, etc.)
/// CRM listens to this event to record customer activity timeline and trigger automated notifications.
/// </summary>
public sealed record OrderStatusChangedIntegrationEvent(
    long OrderId,
    string OrderNumber,
    long? CustomerId,
    byte OldStatus,
    byte NewStatus,
    string StatusName,
    string? Note,
    DateTime ChangedAt,
    string? ChangedByStaffId
) : IntegrationEvent;

