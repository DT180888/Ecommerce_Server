using ECommerce_API.Common.Contracts.Events;
using ECommerce_API.Modules.CRM.Contracts;
using ECommerce_Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.CRM.EventHandlers;

/// <summary>
/// Event handler in CRM module responding to OrderStatusChangedIntegrationEvent.
/// Decoupled from Storefront/Ordering: writes status transition events to Customer Timeline.
/// Injects dedicated ICrmDbContext for strict Level 2 boundary isolation.
/// </summary>
public sealed class OrderStatusChangedCrmHandler(
    ICrmDbContext db,
    ILogger<OrderStatusChangedCrmHandler> logger
) : INotificationHandler<OrderStatusChangedIntegrationEvent>
{
    public async Task Handle(OrderStatusChangedIntegrationEvent notification, CancellationToken ct)
    {
        try
        {
            logger.LogInformation("CRM processing OrderStatusChangedIntegrationEvent for Order #{OrderNumber} -> {StatusName}",
                notification.OrderNumber, notification.StatusName);

            // 1. Resolve CustomerId
            long? customerId = notification.CustomerId;

            if (!customerId.HasValue || customerId.Value <= 0)
            {
                // Fallback to finding customer from earlier OrderPlaced activity for this order
                var priorActivity = await db.CustomerActivities
                    .AsNoTracking()
                    .Where(a => a.EventType == "OrderPlaced" && a.MetadataJson != null && a.MetadataJson.Contains(notification.OrderNumber))
                    .FirstOrDefaultAsync(ct);

                customerId = priorActivity?.CustomerId;
            }

            if (!customerId.HasValue || customerId.Value <= 0)
            {
                logger.LogWarning("No CustomerId found for Order #{OrderNumber}, skipping activity logging.", notification.OrderNumber);
                return;
            }

            // 2. Insert Timeline Activity
            var activity = new CustomerActivity
            {
                CustomerId = customerId.Value,
                EventType = "OrderStatusChanged",
                Title = $"Đơn hàng #{notification.OrderNumber} - {notification.StatusName}",
                Description = string.IsNullOrWhiteSpace(notification.Note)
                    ? $"Trạng thái đơn hàng chuyển thành: {notification.StatusName}"
                    : $"Trạng thái: {notification.StatusName}. Ghi chú: {notification.Note}",
                MetadataJson = JsonSerializer.Serialize(new
                {
                    notification.OrderId,
                    notification.OrderNumber,
                    notification.OldStatus,
                    notification.NewStatus,
                    notification.StatusName,
                    notification.Note,
                    notification.ChangedByStaffId
                }),
                PerformedBy = notification.ChangedByStaffId != null ? "Staff" : "System",
                CreatedAt = notification.ChangedAt
            };

            db.CustomerActivities.Add(activity);
            await db.SaveChangesAsync(ct);

            logger.LogInformation("CRM recorded OrderStatusChanged activity for Customer #{CustomerId}, Order #{OrderNumber}",
                customerId, notification.OrderNumber);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error handling OrderStatusChangedIntegrationEvent for Order #{OrderNumber}", notification.OrderNumber);
        }
    }
}

