using ECommerce_API.Modules.Payments.Contracts.Events;
using ECommerce_API.Common.Contracts.Events;
using ECommerce_Application.Common.Interfaces;
using ECommerce_Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Ordering.Events;

public sealed class PaymentSucceededOrderHandler(
    IApplicationDbContext db,
    ILogger<PaymentSucceededOrderHandler> logger,
    IPublisher publisher
) : INotificationHandler<PaymentSucceededEvent>
{
    public async Task Handle(PaymentSucceededEvent notification, CancellationToken ct)
    {
        var order = await db.Orders.FirstOrDefaultAsync(o => o.OrderId == notification.OrderId, ct);
        if (order == null)
        {
            logger.LogWarning("Không tìm thấy đơn hàng #{OrderId} khi xử lý sự kiện PaymentSucceededEvent.", notification.OrderId);
            return;
        }

        var oldStatus = order.Status == (byte)OrderStatus.Paid
            ? (byte)OrderStatus.AwaitingPayment
            : order.Status;

        if (order.Status != (byte)OrderStatus.Paid)
        {
            order.Status = (byte)OrderStatus.Paid;
            order.PaidAt = notification.PaidAt;
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Order #{OrderId} đã được cập nhật trạng thái Paid từ PaymentSucceededEvent.", order.OrderId);
        }

        try
        {
            await publisher.Publish(new OrderStatusChangedIntegrationEvent(
                OrderId: order.OrderId,
                OrderNumber: order.OrderNumber,
                CustomerId: order.CustomerId,
                OldStatus: oldStatus,
                NewStatus: (byte)OrderStatus.Paid,
                StatusName: OrderStatus.Paid.ToString(),
                Note: $"Thanh toán thành công qua {notification.Provider} (Ref: {notification.ProviderRef ?? "N/A"})",
                ChangedAt: notification.PaidAt,
                ChangedByStaffId: null
            ), ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi publish OrderStatusChangedIntegrationEvent cho Order #{OrderId}", order.OrderId);
        }
    }
}
