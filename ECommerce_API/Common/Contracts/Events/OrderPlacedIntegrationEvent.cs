using System;

namespace ECommerce_API.Common.Contracts.Events;

/// <summary>
/// Published when an order is created (either from Storefront checkout or POS Draft Order).
/// CRM listens to this event to record customer activity timeline, award loyalty points, and update RFM metrics.
/// </summary>
public sealed record OrderPlacedIntegrationEvent(
    long OrderId,
    string OrderNumber,
    long? CustomerId,
    string? UserId,
    string CustomerName,
    string? CustomerEmail,
    string? CustomerPhone,
    long TotalAmountMinor,
    DateTime PlacedAt,
    string Channel // "Storefront" | "POS"
) : IntegrationEvent;

