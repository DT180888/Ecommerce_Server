using ECommerce_API.Common.Extensions;
using ECommerce_API.Modules.Inventory.Contracts;
using ECommerce_Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Inventory.Services;

[RegisterScoped]
public class InventoryModuleService(IApplicationDbContext db) : IInventoryModule
{
    public async Task<SkuStockDto?> GetStockAsync(long skuId, CancellationToken ct = default)
    {
        var inv = await db.Inventories.AsNoTracking().FirstOrDefaultAsync(i => i.SkuId == skuId, ct);
        if (inv == null) return null;

        var available = Math.Max(0, inv.QuantityOnHand - inv.QuantityReserved);
        return new SkuStockDto(inv.SkuId, inv.QuantityOnHand, inv.QuantityReserved, available);
    }

    public async Task<Dictionary<long, SkuStockDto>> GetStocksAsync(List<long> skuIds, CancellationToken ct = default)
    {
        var inventories = await db.Inventories
            .AsNoTracking()
            .Where(i => skuIds.Contains(i.SkuId))
            .ToListAsync(ct);

        return inventories.ToDictionary(
            i => i.SkuId,
            i => new SkuStockDto(
                i.SkuId,
                i.QuantityOnHand,
                i.QuantityReserved,
                Math.Max(0, i.QuantityOnHand - i.QuantityReserved)
            )
        );
    }

    public async Task<bool> CheckAvailabilityAsync(List<StockItemDto> items, CancellationToken ct = default)
    {
        var skuIds = items.Select(x => x.SkuId).Distinct().ToList();
        var inventories = await db.Inventories
            .AsNoTracking()
            .Where(i => skuIds.Contains(i.SkuId))
            .ToDictionaryAsync(i => i.SkuId, ct);

        foreach (var item in items)
        {
            if (!inventories.TryGetValue(item.SkuId, out var inv)) return false;
            if ((inv.QuantityOnHand - inv.QuantityReserved) < item.Quantity) return false;
        }

        return true;
    }

    public async Task<bool> ReserveStockAsync(List<StockItemDto> items, CancellationToken ct = default)
    {
        var skuIds = items.Select(x => x.SkuId).Distinct().ToList();
        var inventories = await db.Inventories
            .Where(i => skuIds.Contains(i.SkuId))
            .ToDictionaryAsync(i => i.SkuId, ct);

        // First pass: verify all items have enough stock
        foreach (var item in items)
        {
            if (!inventories.TryGetValue(item.SkuId, out var inv)) return false;
            if ((inv.QuantityOnHand - inv.QuantityReserved) < item.Quantity) return false;
        }

        // Second pass: apply reservations
        foreach (var item in items)
        {
            var inv = inventories[item.SkuId];
            inv.QuantityReserved += item.Quantity;
            inv.UpdatedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task CommitStockAsync(List<StockItemDto> items, CancellationToken ct = default)
    {
        var skuIds = items.Select(x => x.SkuId).Distinct().ToList();
        var inventories = await db.Inventories
            .Where(i => skuIds.Contains(i.SkuId))
            .ToDictionaryAsync(i => i.SkuId, ct);

        foreach (var item in items)
        {
            if (inventories.TryGetValue(item.SkuId, out var inv))
            {
                inv.QuantityOnHand = Math.Max(0, inv.QuantityOnHand - item.Quantity);
                inv.QuantityReserved = Math.Max(0, inv.QuantityReserved - item.Quantity);
                inv.UpdatedAt = DateTime.UtcNow;
            }
        }

        await db.SaveChangesAsync(ct);
    }

    public async Task ReleaseStockAsync(List<StockItemDto> items, CancellationToken ct = default)
    {
        var skuIds = items.Select(x => x.SkuId).Distinct().ToList();
        var inventories = await db.Inventories
            .Where(i => skuIds.Contains(i.SkuId))
            .ToDictionaryAsync(i => i.SkuId, ct);

        foreach (var item in items)
        {
            if (inventories.TryGetValue(item.SkuId, out var inv))
            {
                inv.QuantityReserved = Math.Max(0, inv.QuantityReserved - item.Quantity);
                inv.UpdatedAt = DateTime.UtcNow;
            }
        }

        await db.SaveChangesAsync(ct);
    }
}
