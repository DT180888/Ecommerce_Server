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
    public static class GetProductSkuById
    {
        public sealed record Response(
            long SkuId,
            long ProductId,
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

        public sealed record Query(long ProductId, long SkuId) : IRequest<Response?>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, Response?>
        {
            public async Task<Response?> Handle(Query q, CancellationToken ct)
            {
                var productExists = await db.Products.AnyAsync(p => p.ProductID == q.ProductId && !p.IsDeleted, ct);
                if (!productExists) return null;

                var sku = await db.ProductSkus
                    .AsNoTracking()
                    .Include(s => s.Inventory)
                    .Include(s => s.Images.Where(i => !i.IsDeleted))
                    .FirstOrDefaultAsync(s => s.Id == q.SkuId && s.ProductId == q.ProductId, ct);

                if (sku is null) return null;

                var options = await db.SkuOptionValues
                    .AsNoTracking()
                    .Include(o => o.Attribute)
                    .Where(o => o.SkuId == q.SkuId)
                    .Select(o => new SkuOptionItem(
                        o.AttributeId,
                        o.Attribute.Name,
                        o.Attribute.Slug,
                        o.Value
                    ))
                    .ToListAsync(ct);

                var inv = sku.Inventory;
                int qoh = inv?.QuantityOnHand ?? 0;
                int qr = inv?.QuantityReserved ?? 0;

                return new Response(
                    sku.Id,
                    sku.ProductId,
                    sku.SkuCode,
                    sku.PriceMinor,
                    sku.IsActive,
                    qoh,
                    qr,
                    qoh - qr,
                    sku.Images.FirstOrDefault()?.Url,
                    options
                );
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/products/{productId:long}/skus/{skuId:long}", async (
                    long productId,
                    long skuId,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var res = await mediator.Send(new Query(productId, skuId), ct);
                    return res is null ? Results.NotFound(ApiResponse.Fail("Không tìm thấy dữ liệu")) : Results.Ok(ApiResponse.Success(res));
                })
                .WithName("GetProductSkuById")
                .WithTags("ProductSkus")
                .AllowAnonymous();
            }
        }
    }
}
