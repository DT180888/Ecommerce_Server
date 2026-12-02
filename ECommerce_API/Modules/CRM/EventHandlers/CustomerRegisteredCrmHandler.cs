using ECommerce_API.Common.Contracts.Events;
using ECommerce_API.Modules.CRM.Contracts;
using ECommerce_Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.CRM.EventHandlers;

/// <summary>
/// Event handler in CRM module responding to CustomerRegisteredIntegrationEvent.
/// Guarantees that an activated user immediately receives an Enterprise Customer record,
/// standard loyalty profile, and an initial timeline event.
/// Injects dedicated ICrmDbContext for strict Level 2 boundary isolation.
/// </summary>
public sealed class CustomerRegisteredCrmHandler(
    ICrmDbContext db,
    ILogger<CustomerRegisteredCrmHandler> logger
) : INotificationHandler<CustomerRegisteredIntegrationEvent>
{
    public async Task Handle(CustomerRegisteredIntegrationEvent notification, CancellationToken ct)
    {
        try
        {
            logger.LogInformation("CRM processing CustomerRegisteredIntegrationEvent for UserId: {UserId}, Email: {Email}",
                notification.UserId, notification.Email);

            // 1. Resolve or Create Enterprise Customer record
            var customer = await db.Customers.FirstOrDefaultAsync(c =>
                c.UserId == notification.UserId ||
                (!string.IsNullOrEmpty(notification.Email) && c.Email == notification.Email), ct);

            if (customer == null)
            {
                customer = new Customer
                {
                    UserId = notification.UserId,
                    FullName = string.IsNullOrWhiteSpace(notification.FullName) ? notification.Email : notification.FullName,
                    Email = notification.Email,
                    Phone = notification.PhoneNumber,
                    CustomerType = "Individual",
                    Source = "Web",
                    FirstSeenAt = notification.RegisteredAt,
                    LastSeenAt = notification.RegisteredAt,
                    CreatedAt = notification.RegisteredAt
                };

                db.Customers.Add(customer);
                await db.SaveChangesAsync(ct);
            }
            else if (string.IsNullOrEmpty(customer.UserId))
            {
                // Link existing guest/POS customer to this new web account
                customer.UserId = notification.UserId;
                if (string.IsNullOrEmpty(customer.Email)) customer.Email = notification.Email;
                if (string.IsNullOrEmpty(customer.Phone)) customer.Phone = notification.PhoneNumber;
                customer.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync(ct);
            }

            // 2. Ensure Loyalty Profile
            var loyaltyProfile = await db.UserLoyaltyProfiles.FirstOrDefaultAsync(p => p.UserId == notification.UserId, ct);
            if (loyaltyProfile == null)
            {
                loyaltyProfile = new UserLoyaltyProfile
                {
                    UserId = notification.UserId,
                    CustomerId = customer.CustomerId,
                    PointsBalance = 0,
                    LifetimePointsEarned = 0,
                    CurrentTier = "Standard",
                    UpdatedAt = DateTime.UtcNow
                };
                db.UserLoyaltyProfiles.Add(loyaltyProfile);
            }
            else if (!loyaltyProfile.CustomerId.HasValue)
            {
                loyaltyProfile.CustomerId = customer.CustomerId;
            }

            // 3. Record Initial Activity Stream Event
            var activity = new CustomerActivity
            {
                CustomerId = customer.CustomerId,
                UserId = customer.UserId,
                EventType = "AccountCreated",
                Title = "Đăng ký tài khoản",
                Description = "Khách hàng đăng ký tài khoản thành công qua Website",
                PerformedBy = "Customer",
                CreatedAt = notification.RegisteredAt
            };
            db.CustomerActivities.Add(activity);

            await db.SaveChangesAsync(ct);
            logger.LogInformation("CRM completed registration sync for Customer #{CustomerId} ({Email})",
                customer.CustomerId, notification.Email);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error handling CustomerRegisteredIntegrationEvent for {Email}", notification.Email);
        }
    }
}

