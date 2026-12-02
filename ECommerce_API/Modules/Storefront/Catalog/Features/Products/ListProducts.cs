using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Features.Products
{
    public static class ListProducts
    {
        public sealed record Response(IEnumerable<ProductDto> Items, int Page, int Size, long Total);

        public sealed record CategoryBriefDto(int CategoryId, string Name, string Slug);
        public sealed record CollectionBriefDto(int CollectionId, string Name, string Slug);
        public sealed record PromotionBriefDto(int PromotionId, string? Code, string Name, byte Type, int Value);

        public sealed record ProductDto(
            long ProductId,
            string Name,
            string Slug,
            string? Description,
            byte Status,
            int? BrandId,
            string? BrandName,
            long MinPriceMinor,
            long MaxPriceMinor,
            string? ThumbnailUrl,
            int SkuCount,
            List<CategoryBriefDto>? Categories = null,
            List<CollectionBriefDto>? Collections = null,
            List<PromotionBriefDto>? Promotions = null
        );

        public sealed record Query(
            string? CategorySlug = null,
            string? BrandSlug = null,
            string? Keyword = null,
            long? MinPrice = null,
            long? MaxPrice = null,
            string? Attrs = null,
            int Page = 1,
            int Size = 20,
            string? SortBy = null,
            string? CollectionSlug = null,
            int? PromotionId = null,
            long? ProductId = null,
            string? ProductIds = null,
            string? Name = null,
            string? Slug = null,
            int? BrandId = null,
            string? BrandIds = null,
            int? CategoryId = null,
            string? CategoryIds = null,
            byte? Status = null,
            string? Statuses = null,
            DateTime? CreatedFrom = null,
            DateTime? CreatedTo = null,
            string? SortDir = null,
            int? CollectionId = null,
            string? CollectionIds = null,
            bool? HasPromotion = null,
            string? Sort = null,
            byte? PromotionType = null,
            byte? PromotionScope = null,
            string? PromotionName = null
        ) : IRequest<Response>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, Response>
        {
            public async Task<Response> Handle(Query q, CancellationToken ct)
            {
                var src = db.Products
                    .AsNoTracking()
                    .Include(p => p.Brand)
                    .Include(p => p.ProductImages)
                    .Include(p => p.ProductSkus)
                    .Include(p => p.ProductCategories)
                    .Include(p => p.ProductCollections).ThenInclude(pc => pc.Collection)
                    .Where(p => !p.IsDeleted);

                // In-Header Column Filter: ProductId or ProductIds
                if (q.ProductId.HasValue)
                {
                    src = src.Where(p => p.ProductID == q.ProductId.Value);
                }
                else if (!string.IsNullOrWhiteSpace(q.ProductIds))
                {
                    var ids = q.ProductIds.Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => long.TryParse(s.Trim(), out var id) ? (long?)id : null)
                        .Where(id => id.HasValue)
                        .Select(id => id!.Value)
                        .ToList();
                    if (ids.Any())
                    {
                        src = src.Where(p => ids.Contains(p.ProductID));
                    }
                }

                // In-Header Column Filter: Name
                if (!string.IsNullOrWhiteSpace(q.Name))
                {
                    var nameTrim = q.Name.Trim();
                    src = src.Where(p => p.Name.Contains(nameTrim));
                }

                // In-Header Column Filter: Slug
                if (!string.IsNullOrWhiteSpace(q.Slug))
                {
                    var slugTrim = q.Slug.Trim();
                    src = src.Where(p => p.Slug.Contains(slugTrim));
                }

                // In-Header Column Filter: CategoryId / CategoryIds / CategorySlug
                if (q.CategoryId.HasValue)
                {
                    src = src.Where(p => p.ProductCategories.Any(pc => pc.CategoryId == q.CategoryId.Value));
                }
                else if (!string.IsNullOrWhiteSpace(q.CategoryIds))
                {
                    var catIdList = q.CategoryIds.Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => int.TryParse(s.Trim(), out var id) ? (int?)id : null)
                        .Where(id => id.HasValue)
                        .Select(id => id!.Value)
                        .ToList();
                    if (catIdList.Any())
                    {
                        src = src.Where(p => p.ProductCategories.Any(pc => catIdList.Contains(pc.CategoryId)));
                    }
                }
                else if (!string.IsNullOrWhiteSpace(q.CategorySlug))
                {
                    var cSlug = q.CategorySlug.Trim();
                    src = src.Where(p => p.ProductCategories.Any(pc => pc.Category.Slug == cSlug));
                }

                // In-Header Column Filter: BrandId / BrandIds / BrandSlug
                if (q.BrandId.HasValue)
                {
                    src = src.Where(p => p.BrandId == q.BrandId.Value);
                }
                else if (!string.IsNullOrWhiteSpace(q.BrandIds))
                {
                    var bIds = q.BrandIds.Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => int.TryParse(s.Trim(), out var id) ? (int?)id : null)
                        .Where(id => id.HasValue)
                        .Select(id => id!.Value)
                        .ToList();
                    if (bIds.Any())
                    {
                        src = src.Where(p => p.BrandId.HasValue && bIds.Contains(p.BrandId.Value));
                    }
                }
                else if (!string.IsNullOrWhiteSpace(q.BrandSlug))
                {
                    var bSlug = q.BrandSlug.Trim();
                    src = src.Where(p => p.Brand != null && p.Brand.Slug == bSlug);
                }

                // In-Header Column Filter: Status / Statuses (0 = Draft, 1 = Published, etc.)
                if (q.Status.HasValue)
                {
                    src = src.Where(p => p.Status == q.Status.Value);
                }
                else if (!string.IsNullOrWhiteSpace(q.Statuses))
                {
                    var stList = q.Statuses.Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => byte.TryParse(s.Trim(), out var st) ? (byte?)st : null)
                        .Where(st => st.HasValue)
                        .Select(st => st!.Value)
                        .ToList();
                    if (stList.Any())
                    {
                        src = src.Where(p => stList.Contains(p.Status));
                    }
                }

                // Text Search (Keyword across Name and Description)
                if (!string.IsNullOrWhiteSpace(q.Keyword))
                {
                    var keyword = q.Keyword.Trim();
                    src = src.Where(p => p.Name.Contains(keyword) || (p.Description != null && p.Description.Contains(keyword)));
                }

                // In-Header Column Filter: MinPrice & MaxPrice
                if (q.MinPrice.HasValue)
                {
                    src = src.Where(p => p.ProductSkus.Any(s => s.IsActive && s.PriceMinor >= q.MinPrice.Value));
                }

                if (q.MaxPrice.HasValue)
                {
                    src = src.Where(p => p.ProductSkus.Any(s => s.IsActive && s.PriceMinor <= q.MaxPrice.Value));
                }

                // In-Header Column Filter: CreatedAt Date Range
                if (q.CreatedFrom.HasValue)
                {
                    src = src.Where(p => p.CreatedAt >= q.CreatedFrom.Value);
                }

                if (q.CreatedTo.HasValue)
                {
                    var toDate = q.CreatedTo.Value.TimeOfDay.TotalSeconds == 0
                        ? q.CreatedTo.Value.Date.AddDays(1).AddTicks(-1)
                        : q.CreatedTo.Value;
                    src = src.Where(p => p.CreatedAt <= toDate);
                }

                // Collection filtering
                if (q.CollectionId.HasValue)
                {
                    src = src.Where(p => p.ProductCollections.Any(pc => pc.CollectionId == q.CollectionId.Value));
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
                        src = src.Where(p => p.ProductCollections.Any(pc => colList.Contains(pc.CollectionId)));
                    }
                }
                else if (!string.IsNullOrWhiteSpace(q.CollectionSlug))
                {
                    var slug = q.CollectionSlug.Trim();
                    src = src.Where(p => p.ProductCollections.Any(pc => pc.Collection.Slug == slug && pc.Collection.IsActive));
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
                            src = src.Where(p =>
                                !promoProdIds.Contains(p.ProductID) &&
                                !p.ProductCategories.Any(pc => promoCatIds.Contains(pc.CategoryId)) &&
                                !p.ProductCollections.Any(pcol => promoColIds.Contains(pcol.CollectionId))
                            );
                        }
                        else
                        {
                            if (hasGlobalScope && (!q.PromotionScope.HasValue || q.PromotionScope.Value == 0))
                            {
                                // Order-wide promotion applies across catalog
                            }
                            else
                            {
                                src = src.Where(p =>
                                    promoProdIds.Contains(p.ProductID) ||
                                    p.ProductCategories.Any(pc => promoCatIds.Contains(pc.CategoryId)) ||
                                    p.ProductCollections.Any(pcol => promoColIds.Contains(pcol.CollectionId))
                                );
                            }
                        }
                    }
                    else
                    {
                        if (q.HasPromotion.HasValue && !q.HasPromotion.Value)
                        {
                            // 0 promotions active -> all products qualify for "no promotion"
                        }
                        else
                        {
                            // Criteria specified but 0 promotions matched
                            src = src.Where(p => false);
                        }
                    }
                }

                // Attribute filtering
                if (!string.IsNullOrWhiteSpace(q.Attrs))
                {
                    var filterParts = q.Attrs.Split('|', StringSplitOptions.RemoveEmptyEntries);
                    foreach (var part in filterParts)
                    {
                        var kv = part.Split(':', 2);
                        if (kv.Length == 2)
                        {
                            var slug = kv[0].Trim();
                            var values = kv[1].Split(',', StringSplitOptions.RemoveEmptyEntries).Select(v => v.Trim()).ToList();
                            if (values.Any())
                            {
                                src = src.Where(p =>
                                    p.ProductAttributeValues.Any(pav => pav.Attribute.Slug == slug && pav.ValueText != null && values.Contains(pav.ValueText)) ||
                                    p.ProductSkus.Any(ps => ps.IsActive && db.SkuOptionValues.Any(sov => sov.SkuId == ps.Id && sov.Attribute.Slug == slug && values.Contains(sov.Value)))
                                );
                            }
                        }
                    }
                }

                // Per-column Sorting (Excel-style)
                var sortField = (q.SortBy ?? "created").ToLowerInvariant();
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
                else if (sortField == "newest")
                {
                    sortField = "created";
                    sortDirection = "desc";
                }
                else if (sortField == "oldest")
                {
                    sortField = "created";
                    sortDirection = "asc";
                }

                bool isAsc = sortDirection == "asc";

                src = sortField switch
                {
                    "id" or "productid" => isAsc ? src.OrderBy(p => p.ProductID) : src.OrderByDescending(p => p.ProductID),
                    "name" => isAsc ? src.OrderBy(p => p.Name) : src.OrderByDescending(p => p.Name),
                    "slug" => isAsc ? src.OrderBy(p => p.Slug) : src.OrderByDescending(p => p.Slug),
                    "price" or "minprice" or "minpriceminor" => isAsc
                        ? src.OrderBy(p => p.ProductSkus.Where(s => s.IsActive).Min(s => (long?)s.PriceMinor) ?? 0)
                        : src.OrderByDescending(p => p.ProductSkus.Where(s => s.IsActive).Max(s => (long?)s.PriceMinor) ?? 0),
                    "status" => isAsc ? src.OrderBy(p => p.Status) : src.OrderByDescending(p => p.Status),
                    "brand" or "brandid" or "brandname" => isAsc
                        ? src.OrderBy(p => p.Brand != null ? p.Brand.Name : "")
                        : src.OrderByDescending(p => p.Brand != null ? p.Brand.Name : ""),
                    "skucount" => isAsc
                        ? src.OrderBy(p => p.ProductSkus.Count(s => s.IsActive))
                        : src.OrderByDescending(p => p.ProductSkus.Count(s => s.IsActive)),
                    "created" or "createdat" or _ => isAsc ? src.OrderBy(p => p.CreatedAt) : src.OrderByDescending(p => p.CreatedAt),
                };

                var total = await src.LongCountAsync(ct);

                var page = Math.Max(1, q.Page);
                var size = Math.Clamp(q.Size, 1, 100);

                var rawItems = await src
                    .Skip((page - 1) * size)
                    .Take(size)
                    .Select(p => new
                    {
                        p.ProductID,
                        p.Name,
                        p.Slug,
                        p.Description,
                        p.Status,
                        p.BrandId,
                        BrandName = p.Brand != null ? p.Brand.Name : null,
                        MinPriceMinor = p.ProductSkus.Where(s => s.IsActive).Min(s => (long?)s.PriceMinor) ?? 0,
                        MaxPriceMinor = p.ProductSkus.Where(s => s.IsActive).Max(s => (long?)s.PriceMinor) ?? 0,
                        ThumbnailUrl = p.ProductImages.Where(i => i.IsPrimary && !i.IsDeleted).Select(i => i.Url).FirstOrDefault() ??
                            p.ProductImages.Where(i => !i.IsDeleted).OrderBy(i => i.SortOrder).Select(i => i.Url).FirstOrDefault(),
                        SkuCount = p.ProductSkus.Count(s => s.IsActive),
                        Categories = p.ProductCategories.Select(pc => new CategoryBriefDto(pc.CategoryId, pc.Category.Name, pc.Category.Slug)).ToList(),
                        Collections = p.ProductCollections.Select(pcol => new CollectionBriefDto(pcol.CollectionId, pcol.Collection.Name, pcol.Collection.Slug)).ToList()
                    })
                    .ToListAsync(ct);

                // Fetch active promotions for these paged products
                var now = DateTime.UtcNow;
                var pIds = rawItems.Select(x => x.ProductID).ToList();
                var cIds = rawItems.SelectMany(x => x.Categories.Select(c => c.CategoryId)).Distinct().ToList();
                var colIds = rawItems.SelectMany(x => x.Collections.Select(c => c.CollectionId)).Distinct().ToList();

                var activePromotions = await db.Promotions
                    .AsNoTracking()
                    .Where(pr => pr.IsActive && (!pr.StartsAt.HasValue || pr.StartsAt <= now) && (!pr.EndsAt.HasValue || pr.EndsAt >= now))
                    .Where(pr =>
                        pr.PromotionProducts.Any(pp => pIds.Contains(pp.ProductId)) ||
                        pr.PromotionCategories.Any(pc => cIds.Contains(pc.CategoryId)) ||
                        pr.PromotionCollections.Any(pcol => colIds.Contains(pcol.CollectionId))
                    )
                    .Select(pr => new
                    {
                        pr.PromotionId,
                        pr.Code,
                        pr.Name,
                        pr.Type,
                        pr.Value,
                        ProductIds = pr.PromotionProducts.Where(pp => pIds.Contains(pp.ProductId)).Select(pp => pp.ProductId).ToList(),
                        CategoryIds = pr.PromotionCategories.Where(pc => cIds.Contains(pc.CategoryId)).Select(pc => pc.CategoryId).ToList(),
                        CollectionIds = pr.PromotionCollections.Where(pcol => colIds.Contains(pcol.CollectionId)).Select(pcol => pcol.CollectionId).ToList()
                    })
                    .ToListAsync(ct);

                var items = rawItems.Select(p =>
                {
                    var pCatIds = p.Categories.Select(c => c.CategoryId).ToHashSet();
                    var pColIds = p.Collections.Select(c => c.CollectionId).ToHashSet();

                    var matchedPromos = activePromotions
                        .Where(pr => pr.ProductIds.Contains(p.ProductID) ||
                                     pr.CategoryIds.Any(cid => pCatIds.Contains(cid)) ||
                                     pr.CollectionIds.Any(cid => pColIds.Contains(cid)))
                        .Select(pr => new PromotionBriefDto(pr.PromotionId, pr.Code, pr.Name, pr.Type, pr.Value))
                        .ToList();

                    return new ProductDto(
                        p.ProductID,
                        p.Name,
                        p.Slug,
                        p.Description,
                        p.Status,
                        p.BrandId,
                        p.BrandName,
                        p.MinPriceMinor,
                        p.MaxPriceMinor,
                        p.ThumbnailUrl,
                        p.SkuCount,
                        p.Categories,
                        p.Collections,
                        matchedPromos
                    );
                }).ToList();

                return new Response(items, page, size, total);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/products", async (
                    [FromQuery] string? categorySlug,
                    [FromQuery] string? brandSlug,
                    [FromQuery] string? keyword,
                    [FromQuery] long? minPrice,
                    [FromQuery] long? maxPrice,
                    [FromQuery] string? attrs,
                    [FromQuery] int? page,
                    [FromQuery] int? size,
                    [FromQuery] int? pageSize,
                    [FromQuery] string? sortBy,
                    [FromQuery] string? sort,
                    [FromQuery] string? sortDir,
                    [FromQuery] string? collectionSlug,
                    [FromQuery] int? collectionId,
                    [FromQuery] string? collectionIds,
                    [FromQuery] int? promotionId,
                    [FromQuery] bool? hasPromotion,
                    [FromQuery] byte? promotionType,
                    [FromQuery] byte? promotionScope,
                    [FromQuery] string? promotionName,
                    [FromQuery] long? productId,
                    [FromQuery] string? productIds,
                    [FromQuery] string? name,
                    [FromQuery] string? slug,
                    [FromQuery] int? brandId,
                    [FromQuery] string? brandIds,
                    [FromQuery] int? categoryId,
                    [FromQuery] string? categoryIds,
                    [FromQuery] byte? status,
                    [FromQuery] string? statuses,
                    [FromQuery] DateTime? createdFrom,
                    [FromQuery] DateTime? createdTo,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var effectivePage = Math.Max(1, page ?? 1);
                    var effectiveSize = Math.Clamp(size ?? pageSize ?? 20, 1, 100);
                    var effectiveSort = sortBy ?? sort;

                    var query = new Query(
                        categorySlug,
                        brandSlug,
                        keyword,
                        minPrice,
                        maxPrice,
                        attrs,
                        effectivePage,
                        effectiveSize,
                        effectiveSort,
                        collectionSlug,
                        promotionId,
                        productId,
                        productIds,
                        name,
                        slug,
                        brandId,
                        brandIds,
                        categoryId,
                        categoryIds,
                        status,
                        statuses,
                        createdFrom,
                        createdTo,
                        sortDir,
                        collectionId,
                        collectionIds,
                        hasPromotion,
                        effectiveSort,
                        promotionType,
                        promotionScope,
                        promotionName
                    );
                    var res = await mediator.Send(query, ct);
                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("ListProducts")
                .WithTags("Products")
                .AllowAnonymous();
            }
        }
    }
}
