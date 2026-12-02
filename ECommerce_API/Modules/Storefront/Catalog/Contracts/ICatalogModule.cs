using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Contracts;

public sealed record SkuSnapshotDto(
    long SkuId,
    long ProductId,
    string ProductName,
    string SkuCode,
    long PriceMinor,
    bool IsActive,
    List<long> CategoryIds
);

public interface ICatalogModule
{
    Task<SkuSnapshotDto?> GetSkuSnapshotAsync(long skuId, CancellationToken ct = default);
    Task<Dictionary<long, SkuSnapshotDto>> GetSkuSnapshotsAsync(List<long> skuIds, CancellationToken ct = default);
    Task<bool> SkuExistsAndActiveAsync(long skuId, CancellationToken ct = default);
}
