using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Features.Products.Skus
{
    public static class ListProductSkus
    {
        public sealed record SkuItem(
            long SkuId,
            string SkuCode,
            long PriceMinor,
            bool IsActive,
            int QuantityOnHand,
            int QuantityReserved,
            int Available,
            string? ImageUrl,
            List<SkuOptionItem> Options
        );

        public sealed record SkuOptionItem(int AttributeId, string AttributeName, string AttributeSlug, string Value);

        public sealed record Query(long ProductId) : IRequest<List<SkuItem>>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, List<SkuItem>>
        {
            public async Task<List<SkuItem>> Handle(Query q, CancellationToken ct)
            {
                var productExists = await db.Products.AnyAsync(p => p.ProductID == q.ProductId && !p.IsDeleted, ct);
                if (!productExists)
                    throw new KeyNotFoundException("Product not found.");

                var skus = await db.ProductSkus
                    .AsNoTracking()
                    .Include(s => s.Inventory)
                    .Include(s => s.Images.Where(i => !i.IsDeleted))
                    .Where(s => s.ProductId == q.ProductId)
                    .ToListAsync(ct);

                var skuIds = skus.Select(s => s.Id).ToList();

                var allOptions = await db.SkuOptionValues
                    .AsNoTracking()
                    .Include(o => o.Attribute)
                    .Where(o => skuIds.Contains(o.SkuId))
                    .ToListAsync(ct);

                var result = new List<SkuItem>();

                foreach (var s in skus)
                {
                    var options = allOptions
                        .Where(o => o.SkuId == s.Id)
                        .Select(o => new SkuOptionItem(
                            o.AttributeId,
                            o.Attribute.Name,
                            o.Attribute.Slug,
                            o.Value
                        ))
                        .ToList();

                    var inv = s.Inventory;
                    int qoh = inv?.QuantityOnHand ?? 0;
                    int qr = inv?.QuantityReserved ?? 0;

                    result.Add(new SkuItem(
                        s.Id,
                        s.SkuCode,
                        s.PriceMinor,
                        s.IsActive,
                        qoh,
                        qr,
                        qoh - qr,
                        s.Images.FirstOrDefault()?.Url,
                        options
                    ));
                }

                return result;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/products/{productId:long}/skus", async (
                    long productId,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var res = await mediator.Send(new Query(productId), ct);
                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("ListProductSkus")
                .WithTags("ProductSkus")
                .AllowAnonymous();
            }
        }
    }
}
