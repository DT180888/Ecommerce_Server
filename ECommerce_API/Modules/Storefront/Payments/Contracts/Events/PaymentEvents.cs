using MediatR;
using System;

namespace ECommerce_API.Modules.Payments.Contracts.Events;

public sealed record PaymentSucceededEvent(
    long OrderId,
    long PaymentId,
    string Provider,
    string? ProviderRef,
    long AmountMinor,
    DateTime PaidAt
) : INotification;

public sealed record PaymentFailedEvent(
    long OrderId,
    string Provider,
    string Reason,
    DateTime FailedAt
) : INotification;
