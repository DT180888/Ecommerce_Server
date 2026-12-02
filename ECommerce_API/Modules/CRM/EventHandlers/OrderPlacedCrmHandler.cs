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
/// Event handler in CRM module responding to OrderPlacedIntegrationEvent.
/// Decoupled from Storefront and POS logic: updates Customer metrics, activity stream, and loyalty points.
/// Injects dedicated ICrmDbContext for strict Level 2 boundary isolation.
/// </summary>
public sealed class OrderPlacedCrmHandler(
    ICrmDbContext db,
    ILogger<OrderPlacedCrmHandler> logger
) : INotificationHandler<OrderPlacedIntegrationEvent>
{
    public async Task Handle(OrderPlacedIntegrationEvent notification, CancellationToken ct)
    {
        try
        {
            logger.LogInformation("CRM processing OrderPlacedIntegrationEvent for Order #{OrderNumber} (Id: {OrderId})",
                notification.OrderNumber, notification.OrderId);

            // 1. Resolve or Create Enterprise Customer record
            Customer? customer = null;

            if (notification.CustomerId.HasValue && notification.CustomerId.Value > 0)
            {
                customer = await db.Customers.FirstOrDefaultAsync(c => c.CustomerId == notification.CustomerId.Value, ct);
            }

            if (customer == null && !string.IsNullOrEmpty(notification.UserId))
            {
                customer = await db.Customers.FirstOrDefaultAsync(c => c.UserId == notification.UserId, ct);
            }

            if (customer == null && !string.IsNullOrEmpty(notification.CustomerEmail))
            {
                customer = await db.Customers.FirstOrDefaultAsync(c => c.Email == notification.CustomerEmail, ct);
            }

            if (customer == null && !string.IsNullOrEmpty(notification.CustomerPhone))
            {
                customer = await db.Customers.FirstOrDefaultAsync(c => c.Phone == notification.CustomerPhone, ct);
            }

            // If customer does not exist (e.g. Guest checkout or quick POS customer), create new
            if (customer == null)
            {
                customer = new Customer
                {
                    UserId = notification.UserId,
                    FullName = string.IsNullOrWhiteSpace(notification.CustomerName) ? "Khách mua hàng" : notification.CustomerName,
                    Email = notification.CustomerEmail,
                    Phone = notification.CustomerPhone,
                    CustomerType = "Individual",
                    Source = notification.Channel == "POS" ? "POS_Counter" : "Storefront",
                    FirstSeenAt = notification.PlacedAt,
                    LastSeenAt = notification.PlacedAt,
                    CreatedAt = notification.PlacedAt
                };

                db.Customers.Add(customer);
                await db.SaveChangesAsync(ct);
            }

            // 2. Update Customer Aggregated Metrics
            customer.TotalSpendMinor += notification.TotalAmountMinor;
            customer.TotalOrdersCount += 1;
            customer.LastSeenAt = notification.PlacedAt;
            customer.UpdatedAt = DateTime.UtcNow;

            // 3. Record Activity Stream Event
            var activity = new CustomerActivity
            {
                CustomerId = customer.CustomerId,
                UserId = customer.UserId,
                EventType = "OrderPlaced",
                Title = $"Đơn hàng #{notification.OrderNumber}",
                Description = $"Đã tạo đơn hàng qua kênh {notification.Channel} với giá trị {notification.TotalAmountMinor:N0} đ",
                MetadataJson = JsonSerializer.Serialize(new
                {
                    notification.OrderId,
                    notification.OrderNumber,
                    notification.TotalAmountMinor,
                    notification.Channel,
                    notification.PlacedAt
                }),
                PerformedBy = notification.Channel == "POS" ? "Staff" : "Customer",
                CreatedAt = notification.PlacedAt
            };
            db.CustomerActivities.Add(activity);

            // Loyalty points are awarded strictly when the order reaches Completed via LoyaltyEngine.AddPointsForCompletedOrderAsync
            // (prevents awarding points for unpaid/cancelled orders and avoids blocking LoyaltyEngine's duplicate check).

            await db.SaveChangesAsync(ct);
            logger.LogInformation("CRM successfully processed OrderPlacedIntegrationEvent for Order #{OrderNumber}", notification.OrderNumber);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error handling OrderPlacedIntegrationEvent for Order #{OrderNumber}", notification.OrderNumber);
        }
    }
}

