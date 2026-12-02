using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Ordering.Contracts;

public sealed record OrderSummaryDto(
    long OrderId,
    string OrderNumber,
    string? UserId,
    byte Status,
    long? TotalMinor,
    System.DateTime CreatedAt
);

public interface IOrderingModule
{
    Task<OrderSummaryDto?> GetOrderByIdAsync(long orderId, CancellationToken ct = default);
    Task<bool> HasUserPurchasedProductAsync(string userId, long productId, CancellationToken ct = default);
}
