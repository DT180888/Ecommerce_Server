using ECommerce_API.Common.Extensions;
using ECommerce_API.Modules.Catalog.Contracts;
using ECommerce_Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Services;

[RegisterScoped]
public class CatalogModuleService(IApplicationDbContext db) : ICatalogModule
{
    public async Task<SkuSnapshotDto?> GetSkuSnapshotAsync(long skuId, CancellationToken ct = default)
    {
        var sku = await db.ProductSkus
            .Include(s => s.Product).ThenInclude(p => p.ProductCategories)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == skuId, ct);

        if (sku == null) return null;

        var categoryIds = sku.Product.ProductCategories.Select(c => (long)c.CategoryId).ToList();

        return new SkuSnapshotDto(
            sku.Id,
            sku.ProductId,
            sku.Product.Name,
            sku.SkuCode,
            sku.PriceMinor,
            sku.IsActive,
            categoryIds
        );
    }

    public async Task<Dictionary<long, SkuSnapshotDto>> GetSkuSnapshotsAsync(List<long> skuIds, CancellationToken ct = default)
    {
        var skus = await db.ProductSkus
            .Include(s => s.Product).ThenInclude(p => p.ProductCategories)
            .AsNoTracking()
            .Where(s => skuIds.Contains(s.Id))
            .ToListAsync(ct);

        return skus.ToDictionary(
            s => s.Id,
            s => new SkuSnapshotDto(
                s.Id,
                s.ProductId,
                s.Product.Name,
                s.SkuCode,
                s.PriceMinor,
                s.IsActive,
                s.Product.ProductCategories.Select(c => (long)c.CategoryId).ToList()
            )
        );
    }

    public async Task<bool> SkuExistsAndActiveAsync(long skuId, CancellationToken ct = default)
    {
        return await db.ProductSkus.AnyAsync(s => s.Id == skuId && s.IsActive, ct);
    }
}
