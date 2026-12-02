using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Features.Products.Skus
{
    public static class ListAllSkus
    {
        public sealed record Response(IEnumerable<SkuDto> Items, int Page, int Size, long Total);

        public sealed record CategoryBriefDto(int CategoryId, string Name, string Slug);
        public sealed record CollectionBriefDto(int CollectionId, string Name, string Slug);
        public sealed record PromotionBriefDto(int PromotionId, string? Code, string Name, byte Type, int Value);

        public sealed record SkuDto(
            long SkuId,
            string SkuCode,
            long PriceMinor,
            bool IsActive,
            long ProductId,
            string ProductName,
            int QuantityOnHand,
            int QuantityReserved,
            int Available,
            string? ImageUrl,
            List<SkuOptionItem> Options,
            int? BrandId = null,
            string? BrandName = null,
            List<CategoryBriefDto>? Categories = null,
            List<CollectionBriefDto>? Collections = null,
            List<PromotionBriefDto>? Promotions = null
        );

        public sealed record SkuOptionItem(int AttributeId, string AttributeName, string AttributeSlug, string Value);

        public sealed record Query(
            string? SkuCode = null,
            string? ProductName = null,
            long? MinPrice = null,
            long? MaxPrice = null,
            int? MinStock = null,
            int? MaxStock = null,
            bool? IsActive = null,
            int Page = 1,
            int Size = 20,
            string? SortBy = null,
            string? SortDir = null,
            long? SkuId = null,
            long? ProductId = null,
            int? BrandId = null,
            string? BrandIds = null,
            int? CategoryId = null,
            string? CategoryIds = null,
            int? CollectionId = null,
            string? CollectionIds = null,
            int? PromotionId = null,
            bool? HasPromotion = null,
            byte? PromotionType = null,
            byte? PromotionScope = null,
            string? PromotionName = null
        ) : IRequest<Response>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, Response>
        {
            public async Task<Response> Handle(Query q, CancellationToken ct)
            {
                var src = db.ProductSkus
                    .AsNoTracking()
                    .Include(s => s.Product).ThenInclude(p => p.Brand)
                    .Include(s => s.Product).ThenInclude(p => p.ProductCategories).ThenInclude(pc => pc.Category)
                    .Include(s => s.Product).ThenInclude(p => p.ProductCollections).ThenInclude(pcol => pcol.Collection)
                    .Include(s => s.Inventory)
                    .Include(s => s.Images.Where(i => !i.IsDeleted))
                    .Where(s => !s.Product.IsDeleted);

                // Filters
                if (q.SkuId.HasValue)
                {
                    src = src.Where(s => s.Id == q.SkuId.Value);
                }

                if (q.ProductId.HasValue)
                {
                    src = src.Where(s => s.ProductId == q.ProductId.Value);
                }

                if (!string.IsNullOrWhiteSpace(q.SkuCode))
                {
                    var code = q.SkuCode.Trim();
                    src = src.Where(s => s.SkuCode.Contains(code));
                }

                if (!string.IsNullOrWhiteSpace(q.ProductName))
                {
                    var prodName = q.ProductName.Trim();
                    src = src.Where(s => s.Product.Name.Contains(prodName));
                }

                if (q.MinPrice.HasValue)
                {
                    src = src.Where(s => s.PriceMinor >= q.MinPrice.Value);
                }

                if (q.MaxPrice.HasValue)
                {
                    src = src.Where(s => s.PriceMinor <= q.MaxPrice.Value);
                }

                if (q.MinStock.HasValue)
                {
                    src = src.Where(s => (s.Inventory != null ? s.Inventory.QuantityOnHand : 0) >= q.MinStock.Value);
                }

                if (q.MaxStock.HasValue)
                {
                    src = src.Where(s => (s.Inventory != null ? s.Inventory.QuantityOnHand : 0) <= q.MaxStock.Value);
                }

                if (q.IsActive.HasValue)
                {
                    src = src.Where(s => s.IsActive == q.IsActive.Value);
                }

                // Brand filter
                if (q.BrandId.HasValue)
                {
                    src = src.Where(s => s.Product.BrandId == q.BrandId.Value);
                }
                else if (!string.IsNullOrWhiteSpace(q.BrandIds))
                {
                    var bList = q.BrandIds.Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => int.TryParse(s.Trim(), out var bid) ? (int?)bid : null)
                        .Where(bid => bid.HasValue)
                        .Select(bid => bid!.Value)
                        .ToList();
                    if (bList.Any())
                    {
                        src = src.Where(s => s.Product.BrandId.HasValue && bList.Contains(s.Product.BrandId.Value));
                    }
                }

                // Category filter
                if (q.CategoryId.HasValue)
                {
                    src = src.Where(s => s.Product.ProductCategories.Any(pc => pc.CategoryId == q.CategoryId.Value));
                }
                else if (!string.IsNullOrWhiteSpace(q.CategoryIds))
                {
                    var cList = q.CategoryIds.Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => int.TryParse(s.Trim(), out var cid) ? (int?)cid : null)
                        .Where(cid => cid.HasValue)
                        .Select(cid => cid!.Value)
                        .ToList();
                    if (cList.Any())
                    {
                        src = src.Where(s => s.Product.ProductCategories.Any(pc => cList.Contains(pc.CategoryId)));
                    }
                }

                // Collection filter
                if (q.CollectionId.HasValue)
                {
                    src = src.Where(s => s.Product.ProductCollections.Any(pc => pc.CollectionId == q.CollectionId.Value));
                }
                else if (!string.IsNullOrWhiteSpace(q.CollectionIds))
                {
                    var colList = q.CollectionIds.Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => int.TryParse(s.Trim(), out var cid) ? (int?)cid : null)
                        .Where(cid => cid.HasValue)
                        .Select(cid => cid!.Value)
                        .ToList();
                    if (colList.Any())
                    {
                        src = src.Where(s => s.Product.ProductCollections.Any(pc => colList.Contains(pc.CollectionId)));
                    }
                }

                // --- UNIFIED PROMOTION FILTERING ---
                bool hasPromoFilter = q.PromotionId.HasValue ||
                                      q.PromotionType.HasValue ||
                                      q.PromotionScope.HasValue ||
                                      !string.IsNullOrWhiteSpace(q.PromotionName) ||
                                      q.HasPromotion.HasValue;

                if (hasPromoFilter)
                {
                    var filterNow = DateTime.UtcNow;
                    var promoQuery = db.Promotions.AsNoTracking()
                        .Where(pr => pr.IsActive && (!pr.StartsAt.HasValue || pr.StartsAt <= filterNow) && (!pr.EndsAt.HasValue || pr.EndsAt >= filterNow));

                    if (q.PromotionId.HasValue)
                    {
                        promoQuery = promoQuery.Where(pr => pr.PromotionId == q.PromotionId.Value);
                    }

                    if (q.PromotionType.HasValue)
                    {
                        promoQuery = promoQuery.Where(pr => pr.Type == q.PromotionType.Value);
                    }

                    if (!string.IsNullOrWhiteSpace(q.PromotionName))
                    {
                        var kw = q.PromotionName.Trim();
                        promoQuery = promoQuery.Where(pr => pr.Name.Contains(kw) || (pr.Code != null && pr.Code.Contains(kw)));
                    }

                    if (q.PromotionScope.HasValue)
                    {
                        if (q.PromotionScope.Value == 3)
                        {
                            // 3 = Collection-scoped
                            promoQuery = promoQuery.Where(pr => pr.PromotionCollections.Any());
                        }
                        else
                        {
                            promoQuery = promoQuery.Where(pr => pr.Scope == q.PromotionScope.Value);
                        }
                    }

                    var matchedPromotions = await promoQuery
                        .Select(pr => new
                        {
                            pr.PromotionId,
                            pr.Scope,
                            ProductIds = pr.PromotionProducts.Select(pp => pp.ProductId).ToList(),
                            CategoryIds = pr.PromotionCategories.Select(pc => pc.CategoryId).ToList(),
                            CollectionIds = pr.PromotionCollections.Select(pcol => pcol.CollectionId).ToList()
                        })
                        .ToListAsync(ct);

                    if (matchedPromotions.Any())
                    {
                        var promoProdIds = new HashSet<long>();
                        var promoCatIds = new HashSet<int>();
                        var promoColIds = new HashSet<int>();
                        bool hasGlobalScope = false;

                        foreach (var pr in matchedPromotions)
                        {
                            if (pr.Scope == 0) hasGlobalScope = true;
                            foreach (var pid in pr.ProductIds) promoProdIds.Add(pid);
                            foreach (var cid in pr.CategoryIds) promoCatIds.Add(cid);
                            foreach (var colId in pr.CollectionIds) promoColIds.Add(colId);
                        }

                        if (q.HasPromotion.HasValue && !q.HasPromotion.Value)
                        {
                            src = src.Where(s =>
                                !promoProdIds.Contains(s.ProductId) &&
                                !s.Product.ProductCategories.Any(pc => promoCatIds.Contains(pc.CategoryId)) &&
                                !s.Product.ProductCollections.Any(pcol => promoColIds.Contains(pcol.CollectionId))
                            );
                        }
                        else
                        {
                            if (hasGlobalScope && (!q.PromotionScope.HasValue || q.PromotionScope.Value == 0))
                            {
                                // Global promotion applies across catalog
                            }
                            else
                            {
                                src = src.Where(s =>
                                    promoProdIds.Contains(s.ProductId) ||
                                    s.Product.ProductCategories.Any(pc => promoCatIds.Contains(pc.CategoryId)) ||
                                    s.Product.ProductCollections.Any(pcol => promoColIds.Contains(pcol.CollectionId))
                                );
                            }
                        }
                    }
                    else
                    {
                        if (q.HasPromotion.HasValue && !q.HasPromotion.Value)
                        {
                            // 0 promotions active -> all SKUs qualify for "no promotion"
                        }
                        else
                        {
                            // Criteria specified but 0 promotions matched
                            src = src.Where(s => false);
                        }
                    }
                }

                // In-Header Column Sorting
                var sortField = (q.SortBy ?? "id").ToLowerInvariant();
                var sortDirection = (q.SortDir ?? "desc").ToLowerInvariant();

                if (sortField.EndsWith("_asc"))
                {
                    sortDirection = "asc";
                    sortField = sortField[..^4];
                }
                else if (sortField.EndsWith("_desc"))
                {
                    sortDirection = "desc";
                    sortField = sortField[..^5];
                }

                bool isAsc = sortDirection == "asc";

                src = sortField switch
                {
                    "id" or "skuid" => isAsc ? src.OrderBy(s => s.Id) : src.OrderByDescending(s => s.Id),
                    "code" or "skucode" => isAsc ? src.OrderBy(s => s.SkuCode) : src.OrderByDescending(s => s.SkuCode),
                    "name" or "productname" or "product" => isAsc ? src.OrderBy(s => s.Product.Name) : src.OrderByDescending(s => s.Product.Name),
                    "brand" or "brandname" => isAsc ? src.OrderBy(s => s.Product.Brand != null ? s.Product.Brand.Name : "") : src.OrderByDescending(s => s.Product.Brand != null ? s.Product.Brand.Name : ""),
                    "price" or "priceminor" or "minprice" => isAsc ? src.OrderBy(s => s.PriceMinor) : src.OrderByDescending(s => s.PriceMinor),
                    "stock" or "quantityonhand" or "inventory" => isAsc 
                        ? src.OrderBy(s => s.Inventory != null ? s.Inventory.QuantityOnHand : 0) 
                        : src.OrderByDescending(s => s.Inventory != null ? s.Inventory.QuantityOnHand : 0),
                    "available" => isAsc
                        ? src.OrderBy(s => s.Inventory != null ? (s.Inventory.QuantityOnHand - s.Inventory.QuantityReserved) : 0)
                        : src.OrderByDescending(s => s.Inventory != null ? (s.Inventory.QuantityOnHand - s.Inventory.QuantityReserved) : 0),
                    "active" or "isactive" or "status" => isAsc ? src.OrderBy(s => s.IsActive) : src.OrderByDescending(s => s.IsActive),
                    _ => isAsc ? src.OrderBy(s => s.Id) : src.OrderByDescending(s => s.Id)
                };

                var total = await src.LongCountAsync(ct);

                var page = Math.Max(1, q.Page);
                var size = Math.Clamp(q.Size, 1, 100);

                var pagedSkus = await src
                    .Skip((page - 1) * size)
                    .Take(size)
                    .ToListAsync(ct);

                var skuIds = pagedSkus.Select(s => s.Id).ToList();

                var allOptions = await db.SkuOptionValues
                    .AsNoTracking()
                    .Include(o => o.Attribute)
                    .Where(o => skuIds.Contains(o.SkuId))
                    .ToListAsync(ct);

                // Fetch active promotions for paged SKUs
                var nowTime = DateTime.UtcNow;
                var pagedProductIds = pagedSkus.Select(s => s.ProductId).Distinct().ToList();
                var pagedCatIds = pagedSkus.SelectMany(s => s.Product.ProductCategories.Select(pc => pc.CategoryId)).Distinct().ToList();
                var pagedColIds = pagedSkus.SelectMany(s => s.Product.ProductCollections.Select(pcol => pcol.CollectionId)).Distinct().ToList();

                var activePromotions = await db.Promotions
                    .AsNoTracking()
                    .Where(pr => pr.IsActive && (!pr.StartsAt.HasValue || pr.StartsAt <= nowTime) && (!pr.EndsAt.HasValue || pr.EndsAt >= nowTime))
                    .Where(pr =>
                        pr.PromotionProducts.Any(pp => pagedProductIds.Contains(pp.ProductId)) ||
                        pr.PromotionCategories.Any(pc => pagedCatIds.Contains(pc.CategoryId)) ||
                        pr.PromotionCollections.Any(pcol => pagedColIds.Contains(pcol.CollectionId))
                    )
                    .Select(pr => new
                    {
                        pr.PromotionId,
                        pr.Code,
                        pr.Name,
                        pr.Type,
                        pr.Value,
                        ProductIds = pr.PromotionProducts.Where(pp => pagedProductIds.Contains(pp.ProductId)).Select(pp => pp.ProductId).ToList(),
                        CategoryIds = pr.PromotionCategories.Where(pc => pagedCatIds.Contains(pc.CategoryId)).Select(pc => pc.CategoryId).ToList(),
                        CollectionIds = pr.PromotionCollections.Where(pcol => pagedColIds.Contains(pcol.CollectionId)).Select(pcol => pcol.CollectionId).ToList()
                    })
                    .ToListAsync(ct);

                var items = new List<SkuDto>();

                foreach (var s in pagedSkus)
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

                    int qoh = s.Inventory?.QuantityOnHand ?? 0;
                    int qr = s.Inventory?.QuantityReserved ?? 0;

                    var sCatIds = s.Product.ProductCategories.Select(pc => pc.CategoryId).ToHashSet();
                    var sColIds = s.Product.ProductCollections.Select(pcol => pcol.CollectionId).ToHashSet();

                    var matchedPromos = activePromotions
                        .Where(pr => pr.ProductIds.Contains(s.ProductId) ||
                                     pr.CategoryIds.Any(cid => sCatIds.Contains(cid)) ||
                                     pr.CollectionIds.Any(cid => sColIds.Contains(cid)))
                        .Select(pr => new PromotionBriefDto(pr.PromotionId, pr.Code, pr.Name, pr.Type, pr.Value))
                        .ToList();

                    var cats = s.Product.ProductCategories
                        .Select(pc => new CategoryBriefDto(pc.CategoryId, pc.Category.Name, pc.Category.Slug))
                        .ToList();

                    var cols = s.Product.ProductCollections
                        .Select(pcol => new CollectionBriefDto(pcol.CollectionId, pcol.Collection.Name, pcol.Collection.Slug))
                        .ToList();

                    items.Add(new SkuDto(
                        s.Id,
                        s.SkuCode,
                        s.PriceMinor,
                        s.IsActive,
                        s.ProductId,
                        s.Product.Name,
                        qoh,
                        qr,
                        qoh - qr,
                        s.Images.FirstOrDefault()?.Url,
                        options,
                        s.Product.BrandId,
                        s.Product.Brand?.Name,
                        cats,
                        cols,
                        matchedPromos
                    ));
                }

                return new Response(items, page, size, total);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/admin/skus", async (
                    [FromQuery] long? skuId,
                    [FromQuery] long? productId,
                    [FromQuery] string? skuCode,
                    [FromQuery] string? productName,
                    [FromQuery] long? minPrice,
                    [FromQuery] long? maxPrice,
                    [FromQuery] int? minStock,
                    [FromQuery] int? maxStock,
                    [FromQuery] bool? isActive,
                    [FromQuery] int? brandId,
                    [FromQuery] string? brandIds,
                    [FromQuery] int? categoryId,
                    [FromQuery] string? categoryIds,
                    [FromQuery] int? collectionId,
                    [FromQuery] string? collectionIds,
                    [FromQuery] int? promotionId,
                    [FromQuery] bool? hasPromotion,
                    [FromQuery] byte? promotionType,
                    [FromQuery] byte? promotionScope,
                    [FromQuery] string? promotionName,
                    [FromQuery] int? page,
                    [FromQuery] int? size,
                    [FromQuery] int? pageSize,
                    [FromQuery] string? sortBy,
                    [FromQuery] string? sort,
                    [FromQuery] string? sortDir,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var effectivePage = Math.Max(1, page ?? 1);
                    var effectiveSize = Math.Clamp(size ?? pageSize ?? 20, 1, 100);
                    var effectiveSort = sortBy ?? sort;

                    var query = new Query(
                        skuCode,
                        productName,
                        minPrice,
                        maxPrice,
                        minStock,
                        maxStock,
                        isActive,
                        effectivePage,
                        effectiveSize,
                        effectiveSort,
                        sortDir,
                        skuId,
                        productId,
                        brandId,
                        brandIds,
                        categoryId,
                        categoryIds,
                        collectionId,
                        collectionIds,
                        promotionId,
                        hasPromotion,
                        promotionType,
                        promotionScope,
                        promotionName
                    );
                    var res = await mediator.Send(query, ct);
                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("ListAllSkus")
                .WithTags("AdminSkus")
                .RequireAuthorization(Permissions.Products.View);
            }
        }
    }
}
