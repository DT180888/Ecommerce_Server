using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_Application.Common.Interfaces;
using ECommerce_Domain.Entities;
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

namespace ECommerce_API.Modules.Catalog.Features.Categories
{
    public record CategoryDto(
        int CategoryId,
        string Name,
        string Slug,
        int? ParentId,
        DateTime CreatedAt,
        bool IsFeatured,
        string? ImageUrl,
        int ProductCount,
        int ChildCount
    );

    public static class ListCategories
    {
        public sealed record Query(
            string? Keyword = null,
            string? Sort = null,
            int Page = 1,
            int Size = 20,
            string? Name = null,
            string? Slug = null,
            int? ParentId = null,
            bool? IsFeatured = null,
            DateTime? CreatedFrom = null,
            DateTime? CreatedTo = null,
            string? SortBy = null,
            string? SortDir = null
        ) : IRequest<(IEnumerable<CategoryDto> Items, long Total)>;

        internal sealed class Handler(IApplicationDbContext db)
            : IRequestHandler<Query, (IEnumerable<CategoryDto>, long)>
        {
            public async Task<(IEnumerable<CategoryDto>, long)> Handle(Query q, CancellationToken ct)
            {
                var src = db.Categories.Where(c => !c.IsDeleted);

                if (!string.IsNullOrWhiteSpace(q.Keyword))
                    src = src.Where(c => c.Name.Contains(q.Keyword) || c.Slug.Contains(q.Keyword));

                if (!string.IsNullOrWhiteSpace(q.Name))
                    src = src.Where(c => c.Name.Contains(q.Name.Trim()));

                if (!string.IsNullOrWhiteSpace(q.Slug))
                    src = src.Where(c => c.Slug.Contains(q.Slug.Trim()));

                if (q.ParentId.HasValue)
                    src = src.Where(c => c.ParentId == q.ParentId.Value);

                if (q.IsFeatured.HasValue)
                    src = src.Where(c => c.IsFeatured == q.IsFeatured.Value);

                if (q.CreatedFrom.HasValue)
                    src = src.Where(c => c.CreatedAt >= q.CreatedFrom.Value);

                if (q.CreatedTo.HasValue)
                {
                    var toDate = q.CreatedTo.Value.TimeOfDay.TotalSeconds == 0
                        ? q.CreatedTo.Value.Date.AddDays(1).AddTicks(-1)
                        : q.CreatedTo.Value;
                    src = src.Where(c => c.CreatedAt <= toDate);
                }

                var total = await src.LongCountAsync(ct);

                // Sorting
                var rawSort = !string.IsNullOrWhiteSpace(q.SortBy) ? q.SortBy : q.Sort;
                var sortField = (rawSort ?? "created").ToLowerInvariant();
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

                IOrderedQueryable<Category> orderedSrc = sortField switch
                {
                    "name" => isAsc ? src.OrderBy(c => c.Name) : src.OrderByDescending(c => c.Name),
                    "id" or "categoryid" => isAsc ? src.OrderBy(c => c.CategoryId) : src.OrderByDescending(c => c.CategoryId),
                    "slug" => isAsc ? src.OrderBy(c => c.Slug) : src.OrderByDescending(c => c.Slug),
                    "featured" or "isfeatured" => isAsc ? src.OrderBy(c => c.IsFeatured).ThenByDescending(c => c.CreatedAt) : src.OrderByDescending(c => c.IsFeatured).ThenByDescending(c => c.CreatedAt),
                    "products" or "productcount" => isAsc ? src.OrderBy(c => c.ProductCategories.Count) : src.OrderByDescending(c => c.ProductCategories.Count),
                    _ => isAsc ? src.OrderBy(c => c.CreatedAt) : src.OrderByDescending(c => c.CreatedAt),
                };

                var items = await orderedSrc
                    .Skip((q.Page - 1) * q.Size)
                    .Take(q.Size)
                    .Select(c => new CategoryDto(
                        c.CategoryId,
                        c.Name,
                        c.Slug,
                        c.ParentId,
                        c.CreatedAt,
                        c.IsFeatured,
                        c.ImageUrl,
                        c.ProductCategories.Count(),
                        c.Children.Count
                    ))
                    .ToListAsync(ct);

                return (items, total);
            }
        }

        public sealed record CategoryItemResponse(
            int CategoryId,
            string Name,
            string Slug,
            int? ParentId,
            DateTime CreatedAt,
            bool IsFeatured,
            string? ImageUrl,
            int ProductCount,
            int ChildCount
        );

        public sealed record Response(
            IEnumerable<CategoryItemResponse> Items,
            int Page,
            int Size,
            long Total
        );

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/categories", async (
                    [FromQuery] string? keyword,
                    [FromQuery] string? sort,
                    [FromQuery] string? sortBy,
                    [FromQuery] string? sortDir,
                    [FromQuery] string? name,
                    [FromQuery] string? slug,
                    [FromQuery] int? parentId,
                    [FromQuery] bool? isFeatured,
                    [FromQuery] DateTime? createdFrom,
                    [FromQuery] DateTime? createdTo,
                    [FromQuery] int? page,
                    [FromQuery] int? size,
                    [FromQuery] int? pageSize,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var p = Math.Max(1, page ?? 1);
                    var s = Math.Clamp(size ?? pageSize ?? 20, 1, 100);
                    var query = new Query(
                        keyword,
                        sort,
                        p,
                        s,
                        name,
                        slug,
                        parentId,
                        isFeatured,
                        createdFrom,
                        createdTo,
                        sortBy,
                        sortDir
                    );
                    var (items, total) = await mediator.Send(query, ct);

                    var res = new Response(
                        items.Select(d => new CategoryItemResponse(
                            d.CategoryId, d.Name, d.Slug, d.ParentId, d.CreatedAt,
                            d.IsFeatured, d.ImageUrl, d.ProductCount, d.ChildCount)),
                        p, s, total);

                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("ListCategories")
                .WithTags("Categories")
                .AllowAnonymous();
            }
        }
    }
}
