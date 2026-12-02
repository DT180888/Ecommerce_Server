using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Contracts.Events;
using ECommerce_API.Common.Security;
using ECommerce_Domain.Entities;
using ECommerce_Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Ordering.Features.Orders
{
    public static class ConfirmOrderPaid
    {
        public sealed record Request(
            string Provider,
            string? ProviderRef,
            long AmountMinor,
            string? RawPayload
        );

        public sealed record Command(
            long OrderId,
            string Provider,
            string? ProviderRef,
            long AmountMinor,
            string? RawPayload
        ) : IRequest;

        internal sealed class Handler(
            IApplicationDbContext db,
            IPublisher publisher,
            IUserContext userContext
        ) : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                var order = await db.Orders
                    .Include(o => o.OrderItems)
                    .FirstOrDefaultAsync(o => o.OrderId == c.OrderId, ct);

                if (order is null)
                    throw new KeyNotFoundException("Order not found.");

                var status = (OrderStatus)order.Status;

                if (status is OrderStatus.Paid or OrderStatus.Completed or OrderStatus.Refunded)
                    throw new InvalidOperationException("Order is already paid or completed.");

                if (status is OrderStatus.Cancelled)
                    throw new InvalidOperationException("Cannot pay a cancelled order.");

                if (order.ExpiresAt is not null && order.ExpiresAt < DateTime.UtcNow)
                    throw new InvalidOperationException("Order is expired.");

                if (order.TotalMinor is null)
                    throw new InvalidOperationException("Order total is not set.");

                if (c.AmountMinor != order.TotalMinor.Value)
                    throw new InvalidOperationException("Payment amount does not match order total.");

                var now = DateTime.UtcNow;

                var payment = new Payment
                {
                    OrderId = order.OrderId,
                    Provider = c.Provider,
                    ProviderRef = c.ProviderRef,
                    AmountMinor = c.AmountMinor,
                    Status = (byte)PaymentStatus.Paid,
                    PaidAt = now,
                    RawPayload = c.RawPayload,
                    CreatedAt = now
                };

                db.Payments.Add(payment);

                var oldStatus = order.Status;
                order.Status = (byte)OrderStatus.Paid;
                order.PaidAt = now;

                var skuIds = order.OrderItems
                    .Select(oi => oi.SkuId)
                    .Distinct()
                    .ToList();

                var inventories = await db.Inventories
                    .Where(inv => skuIds.Contains(inv.SkuId))
                    .ToDictionaryAsync(inv => inv.SkuId, ct);

                foreach (var oi in order.OrderItems)
                {
                    if (!inventories.TryGetValue(oi.SkuId, out var inv))
                        throw new InvalidOperationException($"Inventory not found for SKU {oi.SkuId}.");

                    inv.QuantityOnHand -= oi.Qty;
                    if (inv.QuantityOnHand < 0)
                        throw new InvalidOperationException($"Inventory for SKU {oi.SkuId} is negative after payment.");

                    inv.QuantityReserved -= oi.Qty;
                    if (inv.QuantityReserved < 0)
                        inv.QuantityReserved = 0;

                    inv.UpdatedAt = now;
                }

                await db.SaveChangesAsync(ct);

                try
                {
                    await publisher.Publish(new OrderStatusChangedIntegrationEvent(
                        OrderId: order.OrderId,
                        OrderNumber: order.OrderNumber,
                        CustomerId: order.CustomerId,
                        OldStatus: oldStatus,
                        NewStatus: (byte)OrderStatus.Paid,
                        StatusName: OrderStatus.Paid.ToString(),
                        Note: $"Xác nhận thanh toán thủ công qua {c.Provider} (Ref: {c.ProviderRef ?? "N/A"})",
                        ChangedAt: now,
                        ChangedByStaffId: userContext.UserId
                    ), ct);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Integration Event Error] Failed to publish OrderStatusChangedIntegrationEvent: {ex.Message}");
                }
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/orders/{id:long}/confirm-payment", async (
                    long id,
                    Request req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    await mediator.Send(new Command(
                        id,
                        req.Provider,
                        req.ProviderRef,
                        req.AmountMinor,
                        req.RawPayload
                    ), ct);

                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                })
                .WithName("ConfirmOrderPaid")
                .WithTags("Orders")
                .RequireAuthorization(Permissions.Orders.Edit);
            }
        }
    }
}
