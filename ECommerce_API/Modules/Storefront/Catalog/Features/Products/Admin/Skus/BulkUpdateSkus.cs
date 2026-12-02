using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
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

namespace ECommerce_API.Modules.Catalog.Features.Products.Skus
{
    public static class BulkUpdateSkus
    {
        // --- 1. Bulk Price Update ---
        public sealed record BulkPriceRequest(List<long> SkuIds, string UpdateType, long Value);
        public sealed record BulkPriceCommand(List<long> SkuIds, string UpdateType, long Value) : IRequest;

        internal sealed class BulkPriceHandler(IApplicationDbContext db) : IRequestHandler<BulkPriceCommand>
        {
            public async Task Handle(BulkPriceCommand c, CancellationToken ct)
            {
                if (c.SkuIds == null || !c.SkuIds.Any()) return;

                var skus = await db.ProductSkus
                    .Where(s => c.SkuIds.Contains(s.Id))
                    .ToListAsync(ct);

                foreach (var sku in skus)
                {
                    if (c.UpdateType == "Set")
                    {
                        sku.PriceMinor = c.Value;
                    }
                    else if (c.UpdateType == "AdjustAmount")
                    {
                        sku.PriceMinor = Math.Max(0, sku.PriceMinor + c.Value);
                    }
                    else if (c.UpdateType == "AdjustPercentage")
                    {
                        double multiplier = 1 + ((double)c.Value / 100.0);
                        sku.PriceMinor = Math.Max(0, (long)Math.Round(sku.PriceMinor * multiplier));
                    }
                }

                await db.SaveChangesAsync(ct);
            }
        }

        // --- 2. Bulk Stock Update ---
        public sealed record BulkStockRequest(List<long> SkuIds, string UpdateType, int Quantity);
        public sealed record BulkStockCommand(List<long> SkuIds, string UpdateType, int Quantity) : IRequest;

        internal sealed class BulkStockHandler(IApplicationDbContext db) : IRequestHandler<BulkStockCommand>
        {
            public async Task Handle(BulkStockCommand c, CancellationToken ct)
            {
                if (c.SkuIds == null || !c.SkuIds.Any()) return;

                var inventories = await db.Inventories
                    .Where(i => c.SkuIds.Contains(i.SkuId))
                    .ToListAsync(ct);

                var existingSkuIds = inventories.Select(i => i.SkuId).ToHashSet();

                // Update existing inventories
                foreach (var inv in inventories)
                {
                    if (c.UpdateType == "Set")
                    {
                        inv.QuantityOnHand = Math.Max(0, c.Quantity);
                    }
                    else if (c.UpdateType == "Adjust")
                    {
                        inv.QuantityOnHand = Math.Max(0, inv.QuantityOnHand + c.Quantity);
                    }
                    inv.UpdatedAt = DateTime.UtcNow;
                }

                // If some SKUs don't have inventory records yet, create them (only if Set)
                var missingSkuIds = c.SkuIds.Where(id => !existingSkuIds.Contains(id)).ToList();
                if (missingSkuIds.Any())
                {
                    foreach (var skuId in missingSkuIds)
                    {
                        int qoh = c.UpdateType == "Set" ? Math.Max(0, c.Quantity) : Math.Max(0, c.Quantity);
                        var newInv = new ECommerce_Domain.Entities.Inventory
                        {
                            SkuId = skuId,
                            QuantityOnHand = qoh,
                            QuantityReserved = 0,
                            ReorderPoint = 5,
                            UpdatedAt = DateTime.UtcNow
                        };
                        db.Inventories.Add(newInv);
                    }
                }

                await db.SaveChangesAsync(ct);
            }
        }

        // --- 3. Bulk Status Update ---
        public sealed record BulkStatusRequest(List<long> SkuIds, bool IsActive);
        public sealed record BulkStatusCommand(List<long> SkuIds, bool IsActive) : IRequest;

        internal sealed class BulkStatusHandler(IApplicationDbContext db) : IRequestHandler<BulkStatusCommand>
        {
            public async Task Handle(BulkStatusCommand c, CancellationToken ct)
            {
                if (c.SkuIds == null || !c.SkuIds.Any()) return;

                var skus = await db.ProductSkus
                    .Where(s => c.SkuIds.Contains(s.Id))
                    .ToListAsync(ct);

                foreach (var sku in skus)
                {
                    sku.IsActive = c.IsActive;
                }

                await db.SaveChangesAsync(ct);
            }
        }

        // --- Endpoint Registration ---
        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/admin/skus/bulk-price", async (
                    BulkPriceRequest req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    await mediator.Send(new BulkPriceCommand(req.SkuIds, req.UpdateType, req.Value), ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                })
                .WithName("BulkUpdateSkuPrice")
                .WithTags("AdminSkus")
                .RequireAuthorization(Permissions.Products.Edit);

                app.MapPost("api/v1/admin/skus/bulk-stock", async (
                    BulkStockRequest req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    await mediator.Send(new BulkStockCommand(req.SkuIds, req.UpdateType, req.Quantity), ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                })
                .WithName("BulkUpdateSkuStock")
                .WithTags("AdminSkus")
                .RequireAuthorization(Permissions.Products.Edit);

                app.MapPost("api/v1/admin/skus/bulk-status", async (
                    BulkStatusRequest req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    await mediator.Send(new BulkStatusCommand(req.SkuIds, req.IsActive), ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                })
                .WithName("BulkUpdateSkuStatus")
                .WithTags("AdminSkus")
                .RequireAuthorization(Permissions.Products.Edit);
            }
        }
    }
}
