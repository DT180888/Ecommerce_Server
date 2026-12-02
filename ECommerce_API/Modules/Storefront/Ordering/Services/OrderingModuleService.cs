using ECommerce_API.Common.Extensions;
using ECommerce_API.Modules.Ordering.Contracts;
using ECommerce_Application.Common.Interfaces;
using ECommerce_Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Ordering.Services;

[RegisterScoped]
public class OrderingModuleService(IApplicationDbContext db) : IOrderingModule
{
    public async Task<OrderSummaryDto?> GetOrderByIdAsync(long orderId, CancellationToken ct = default)
    {
        var order = await db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.OrderId == orderId, ct);
        if (order == null) return null;

        return new OrderSummaryDto(
            order.OrderId,
            order.OrderNumber,
            order.UserId,
            order.Status,
            order.TotalMinor,
            order.CreatedAt
        );
    }

    public async Task<bool> HasUserPurchasedProductAsync(string userId, long productId, CancellationToken ct = default)
    {
        return await db.Orders
            .AsNoTracking()
            .Where(o => o.UserId == userId && (o.Status == (byte)OrderStatus.Completed || o.Status == (byte)OrderStatus.Delivered))
            .AnyAsync(o => o.OrderItems.Any(i => i.Sku.ProductId == productId), ct);
    }
}
