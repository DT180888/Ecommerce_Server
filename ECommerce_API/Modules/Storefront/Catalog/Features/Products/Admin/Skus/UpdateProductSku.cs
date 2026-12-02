using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
using ECommerce_Domain.Entities;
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

namespace ECommerce_API.Modules.Catalog.Features.Products.Skus
{
    public static class UpdateProductSku
    {
        public sealed record SkuOptionItem(int AttributeId, string Value);

        public sealed record Request(
            string SkuCode,
            long PriceMinor,
            bool IsActive,
            List<SkuOptionItem> Options,
            int QuantityOnHand,
            int ReorderPoint
        );

        public sealed record Command(
            long ProductId,
            long SkuId,
            string SkuCode,
            long PriceMinor,
            bool IsActive,
            List<SkuOptionItem> Options,
            int QuantityOnHand,
            int ReorderPoint
        ) : IRequest;

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.ProductId).GreaterThan(0);
                RuleFor(x => x.SkuId).GreaterThan(0);
                RuleFor(x => x.SkuCode).NotEmpty().MaximumLength(64);
                RuleFor(x => x.PriceMinor).GreaterThanOrEqualTo(0);
                RuleForEach(x => x.Options).ChildRules(r =>
                {
                    r.RuleFor(o => o.AttributeId).GreaterThan(0);
                    r.RuleFor(o => o.Value).NotEmpty().MaximumLength(200);
                });
            }
        }

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                var productExists = await db.Products.AnyAsync(p => p.ProductID == c.ProductId && !p.IsDeleted, ct);
                if (!productExists)
                    throw new KeyNotFoundException("Product not found.");

                var sku = await db.ProductSkus
                    .Include(s => s.Inventory)
                    .FirstOrDefaultAsync(s => s.Id == c.SkuId, ct);

                if (sku is null)
                    throw new KeyNotFoundException("Product SKU not found.");

                if (sku.ProductId != c.ProductId)
                    throw new InvalidOperationException("SKU does not belong to the specified product.");

                var dup = await db.ProductSkus.AnyAsync(s => s.ProductId == c.ProductId && s.Id != c.SkuId && s.SkuCode == c.SkuCode, ct);
                if (dup)
                    throw new InvalidOperationException("SKU code already exists for this product.");

                var optList = c.Options ?? new List<SkuOptionItem>();
                if (optList.Select(o => o.AttributeId).Distinct().Count() != optList.Count)
                    throw new InvalidOperationException("Duplicate attribute in options.");

                if (optList.Count > 0)
                {
                    var attrIds = optList.Select(o => o.AttributeId).Distinct().ToList();
                    var valid = await db.AttributeDefinitions
                        .Where(a => attrIds.Contains(a.AttributeId) && a.IsVariant && !a.IsDeleted)
                        .Select(a => a.AttributeId).ToListAsync(ct);
                    if (valid.Count != attrIds.Count)
                        throw new InvalidOperationException("Some options reference non-variant or deleted attributes.");
                }

                if (db is not DbContext dbContext)
                    throw new InvalidOperationException("Database context is not a DbContext.");

                using var transaction = await dbContext.Database.BeginTransactionAsync(ct);
                try
                {
                    var now = DateTime.UtcNow;

                    sku.SkuCode = c.SkuCode.Trim();
                    sku.PriceMinor = c.PriceMinor;
                    sku.IsActive = c.IsActive;

                    // Update Inventory
                    var inv = sku.Inventory;
                    if (inv is null)
                    {
                        inv = new ECommerce_Domain.Entities.Inventory
                        {
                            SkuId = sku.Id,
                            QuantityOnHand = c.QuantityOnHand,
                            QuantityReserved = 0,
                            ReorderPoint = c.ReorderPoint,
                            UpdatedAt = now
                        };
                        db.Inventories.Add(inv);
                    }
                    else
                    {
                        inv.QuantityOnHand = c.QuantityOnHand;
                        inv.ReorderPoint = c.ReorderPoint;
                        inv.UpdatedAt = now;
                    }

                    // Sync Options
                    var existingOptions = await db.SkuOptionValues
                        .Where(o => o.SkuId == sku.Id)
                        .ToListAsync(ct);

                    db.SkuOptionValues.RemoveRange(existingOptions);

                    foreach (var opt in optList)
                    {
                        db.SkuOptionValues.Add(new SkuOptionValue
                        {
                            SkuId = sku.Id,
                            AttributeId = opt.AttributeId,
                            Value = opt.Value.Trim()
                        });
                    }

                    await db.SaveChangesAsync(ct);
                    await transaction.CommitAsync(ct);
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
                app.MapPut("api/v1/products/{productId:long}/skus/{skuId:long}", async (
                    long productId,
                    long skuId,
                    Request req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    await mediator.Send(new Command(
                        productId,
                        skuId,
                        req.SkuCode,
                        req.PriceMinor,
                        req.IsActive,
                        req.Options,
                        req.QuantityOnHand,
                        req.ReorderPoint
                    ), ct);

                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                })
                .WithName("UpdateProductSku")
                .WithTags("ProductSkus")
                .RequireAuthorization(Permissions.Products.Edit);
            }
        }
    }
}
