using System;

namespace ECommerce_API.Common.Contracts.Events;

/// <summary>
/// Published when a customer completes account registration/activation.
/// CRM listens to this event to guarantee an Enterprise Customer record and initial Loyalty profile.
/// </summary>
public sealed record CustomerRegisteredIntegrationEvent(
    string UserId,
    string Email,
    string FullName,
    string? PhoneNumber,
    DateTime RegisteredAt
) : IntegrationEvent;

