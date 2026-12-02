using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
using ECommerce_Domain.Enums;
using FluentValidation;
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

using ECommerce_Application.Common.Interfaces;
using ECommerce_API.Common.Contracts.Events;

namespace ECommerce_API.Modules.Ordering.Features.Orders.Admin
{
    public static class UpdateOrderStatus
    {
        public sealed record Request(byte Status, string? Note);

        public sealed record Command(long OrderId, byte Status, string? Note) : IRequest;

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.OrderId).GreaterThan(0);
                RuleFor(x => x.Status).Must(s => Enum.IsDefined(typeof(OrderStatus), s))
                    .WithMessage("Invalid order status.");
            }
        }

        internal sealed class Handler(
            IApplicationDbContext db,
            IEmailSender emailSender,
            IEmailTemplateService emailTemplateService,
            IPublisher publisher
        ) : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                var order = await db.Orders
                    .Include(o => o.OrderItems)
                    .FirstOrDefaultAsync(o => o.OrderId == c.OrderId, ct);

                if (order is null)
                    throw new KeyNotFoundException("Order not found.");

                var oldStatus = (OrderStatus)order.Status;
                var newStatus = (OrderStatus)c.Status;

                if (oldStatus == newStatus) return;

                var now = DateTime.UtcNow;

                if (db is not DbContext dbContext)
                    throw new InvalidOperationException("Database context is not a DbContext.");

                using var transaction = await dbContext.Database.BeginTransactionAsync(ct);
                try
                {
                    // Xử lý hoàn kho khi hủy đơn hoặc hoàn tiền
                    if (newStatus == OrderStatus.Cancelled || newStatus == OrderStatus.Refunded)
                    {
                        var skuIds = order.OrderItems.Select(oi => oi.SkuId).Distinct().ToList();
                        var inventories = await db.Inventories
                            .Where(inv => skuIds.Contains(inv.SkuId))
                            .ToDictionaryAsync(inv => inv.SkuId, ct);

                        foreach (var item in order.OrderItems)
                        {
                            if (inventories.TryGetValue(item.SkuId, out var inv))
                            {
                                if (oldStatus == OrderStatus.AwaitingPayment || oldStatus == OrderStatus.Pending)
                                {
                                    inv.QuantityReserved = Math.Max(0, inv.QuantityReserved - item.Qty);
                                }
                                else if (oldStatus == OrderStatus.Paid || oldStatus == OrderStatus.Processing)
                                {
                                    inv.QuantityOnHand += item.Qty;
                                }
                                inv.UpdatedAt = now;
                            }
                        }
                    }

                    order.Status = c.Status;
                    if (!string.IsNullOrWhiteSpace(c.Note))
                    {
                        order.Notes = string.IsNullOrWhiteSpace(order.Notes)
                            ? $"[{now:yyyy-MM-dd HH:mm}]: {c.Note}"
                            : $"{order.Notes}\n[{now:yyyy-MM-dd HH:mm}]: {c.Note}";
                    }

                    if (newStatus == OrderStatus.Completed)
                    {
                        order.CompletedAt = now;
                    }
                    else if (newStatus == OrderStatus.Paid)
                    {
                        order.PaidAt = now;
                    }

                    await db.SaveChangesAsync(ct);
                    await transaction.CommitAsync(ct);

                    // Publish Integration Event to CRM (Decoupled In-Process Mediator)
                    try
                    {
                        await publisher.Publish(new OrderStatusChangedIntegrationEvent(
                            OrderId: order.OrderId,
                            OrderNumber: order.OrderNumber,
                            CustomerId: order.CustomerId,
                            OldStatus: (byte)oldStatus,
                            NewStatus: (byte)newStatus,
                            StatusName: newStatus.ToString(),
                            Note: c.Note,
                            ChangedAt: now,
                            ChangedByStaffId: null
                        ), ct);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[Integration Event Error] Failed to publish OrderStatusChangedIntegrationEvent: {ex.Message}");
                    }

                    // Tu dong tich diem va nang hang neu don hoan tat
                    if (newStatus == OrderStatus.Completed)
                    {
                        try
                        {
                            await ECommerce_API.Modules.Crm.Features.Loyalty.LoyaltyEngine.AddPointsForCompletedOrderAsync(db, order, ct);
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"[Loyalty Error] Failed to award loyalty points: {ex.Message}");
                        }
                    }

                    // Send email notification on status update
                    if (!string.IsNullOrWhiteSpace(order.Email))
                    {
                        string? statusTitle = null;
                        string? statusDesc = null;

                        if (newStatus == OrderStatus.Shipped)
                        {
                            statusTitle = "Đơn hàng đang được vận chuyển";
                            statusDesc = "Đơn hàng của bạn đã được đóng gói cẩn thận và bàn giao cho đơn vị vận chuyển.";
                        }
                        else if (newStatus == OrderStatus.Completed || newStatus == OrderStatus.Delivered)
                        {
                            statusTitle = "Đơn hàng đã hoàn tất";
                            statusDesc = "Đơn hàng của bạn đã được giao thành công. Cảm ơn bạn đã mua sắm tại cửa hàng!";
                        }
                        else if (newStatus == OrderStatus.Cancelled)
                        {
                            statusTitle = "Đơn hàng đã bị hủy";
                            statusDesc = "Đơn hàng của bạn đã bị hủy trên hệ thống.";
                        }

                        if (statusTitle != null && statusDesc != null)
                        {
                            _ = Task.Run(async () =>
                            {
                                try
                                {
                                    var html = emailTemplateService.BuildOrderStatusUpdateHtml(order, statusTitle, statusDesc, c.Note);
                                    await emailSender.SendEmailAsync(order.Email, $"[E-Commerce] {statusTitle} (#{order.OrderNumber})", html);
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"[Email Error] Order status email failed: {ex.Message}");
                                }
                            });
                        }
                    }
                }
                catch (Exception)
                {
                    await transaction.RollbackAsync(ct);
                    throw;
                }
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPatch("api/v1/admin/orders/{id:long}/status", async (
                    long id,
                    Request req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    await mediator.Send(new Command(id, req.Status, req.Note), ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                })
                .WithName("UpdateOrderStatus")
                .WithTags("Admin Orders")
                .RequireAuthorization(Permissions.Orders.Edit);
            }
        }
    }
}
