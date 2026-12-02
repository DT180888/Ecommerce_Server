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

namespace ECommerce_API.Modules.Catalog.Features.Products
{
    public static class GetProductById
    {
        public sealed record Query(long ProductId) : IRequest<Response?>;

        public sealed record Response(
            long ProductId,
            string Name,
            string Slug,
            string? Description,
            byte Status,
            int? BrandId,
            string? BrandName,
            IEnumerable<SkuItem> Skus,
            IEnumerable<ImageItem> Images,
            IEnumerable<int> CategoryIds,
            IEnumerable<int> CollectionIds,
            IEnumerable<AttrItem> Attributes
        );

        public sealed record SkuOptionItem(int AttributeId, string AttributeName, string AttributeSlug, string Value);

        public sealed record SkuItem(
            long SkuId,
            string SkuCode,
            long PriceMinor,
            bool IsActive,
            IEnumerable<SkuOptionItem> Options,
            int QuantityOnHand,
            int QuantityReserved,
            int Available
        );

        public sealed record ImageItem(long ImageId, string Url, bool IsPrimary, int SortOrder, string? SkuCode);

        public sealed record AttrItem(
            int AttributeId,
            string AttributeName,
            string? ValueText,
            decimal? ValueNumber,
            bool? ValueBool
        );

        internal sealed class Handler(IApplicationDbContext db)
          : IRequestHandler<Query, Response?>
        {
            public async Task<Response?> Handle(Query q, CancellationToken ct)
            {
                var p = await db.Products
                    .AsNoTracking()
                    .Include(p => p.Brand)
                    .Include(p => p.ProductAttributeValues)
                        .ThenInclude(pav => pav.Attribute)
                    .Where(p => p.ProductID == q.ProductId && !p.IsDeleted)
                    .Select(p => new Response(
                        p.ProductID,
                        p.Name,
                        p.Slug,
                        p.Description,
                        p.Status,
                        p.BrandId,
                        p.Brand != null ? p.Brand.Name : null,

                        p.ProductSkus
                            .OrderByDescending(s => s.IsActive)
                            .ThenBy(s => s.PriceMinor)
                            .Select(s => new SkuItem(
                                s.Id,
                                s.SkuCode,
                                s.PriceMinor,
                                s.IsActive,
                                db.SkuOptionValues
                                  .Where(o => o.SkuId == s.Id)
                                  .Select(o => new SkuOptionItem(
                                      o.AttributeId,
                                      o.Attribute.Name,
                                      o.Attribute.Slug,
                                      o.Value
                                  ))
                                  .ToList(),
                                db.Inventories
                                   .Where(i => i.SkuId == s.Id)
                                   .Select(i => i.QuantityOnHand)
                                   .FirstOrDefault(),
                                 db.Inventories
                                   .Where(i => i.SkuId == s.Id)
                                   .Select(i => i.QuantityReserved)
                                   .FirstOrDefault(),
                                 db.Inventories
                                   .Where(i => i.SkuId == s.Id)
                                   .Select(i => i.QuantityOnHand - i.QuantityReserved)
                                   .FirstOrDefault()
                             ))
                            .ToList(),

                        p.ProductImages
                            .OrderByDescending(i => i.IsPrimary)
                            .ThenBy(i => i.SortOrder)
                            .Select(i => new ImageItem(i.ImageId, i.Url, i.IsPrimary, i.SortOrder, i.Sku != null ? i.Sku.SkuCode : null))
                            .ToList(),

                        p.ProductCategories
                            .Select(pc => pc.CategoryId)
                            .ToList(),

                        p.ProductCollections
                            .Select(pc => pc.CollectionId)
                            .ToList(),

                        p.ProductAttributeValues
                            .Select(a => new AttrItem(
                                a.AttributeId,
                                a.Attribute.Name,
                                a.ValueText,
                                a.ValueNumber,
                                a.ValueBool
                            ))
                            .ToList()
                    ))
                    .FirstOrDefaultAsync(ct);

                return p;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/products/{id:long}", async (
                    long id,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var res = await mediator.Send(new Query(id), ct);
                    return res is null ? Results.NotFound(ApiResponse.Fail("Không tìm thấy dữ liệu")) : Results.Ok(ApiResponse.Success(res));
                })
                .WithName("GetProductById")
                .WithTags("Products")
                .AllowAnonymous();
            }
        }
    }
}
