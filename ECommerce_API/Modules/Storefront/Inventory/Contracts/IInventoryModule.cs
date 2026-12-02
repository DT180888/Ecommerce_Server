using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Inventory.Contracts;

public sealed record StockItemDto(long SkuId, int Quantity);

public sealed record SkuStockDto(
    long SkuId,
    int QuantityOnHand,
    int QuantityReserved,
    int AvailableQuantity
);

public interface IInventoryModule
{
    Task<SkuStockDto?> GetStockAsync(long skuId, CancellationToken ct = default);
    Task<Dictionary<long, SkuStockDto>> GetStocksAsync(List<long> skuIds, CancellationToken ct = default);
    Task<bool> CheckAvailabilityAsync(List<StockItemDto> items, CancellationToken ct = default);
    Task<bool> ReserveStockAsync(List<StockItemDto> items, CancellationToken ct = default);
    Task CommitStockAsync(List<StockItemDto> items, CancellationToken ct = default);
    Task ReleaseStockAsync(List<StockItemDto> items, CancellationToken ct = default);
}
