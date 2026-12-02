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

namespace ECommerce_API.Modules.Catalog.Features.Brands
{
    public static class ListBrands
    {
        public sealed record Response(IEnumerable<BrandDto> Items, int Page, int Size, long Total);

        public sealed record BrandDto(int BrandId, string Name, string Slug, DateTime CreatedAt);

        public sealed record Query(
            string? Keyword = null,
            int Page = 1,
            int Size = 20,
            string? Name = null,
            string? Slug = null,
            DateTime? CreatedFrom = null,
            DateTime? CreatedTo = null,
            string? SortBy = null,
            string? SortDir = null
        ) : IRequest<Response>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, Response>
        {
            public async Task<Response> Handle(Query q, CancellationToken ct)
            {
                var src = db.Brands.Where(b => !b.IsDeleted);

                if (!string.IsNullOrWhiteSpace(q.Keyword))
                    src = src.Where(b => b.Name.Contains(q.Keyword) || b.Slug.Contains(q.Keyword));

                if (!string.IsNullOrWhiteSpace(q.Name))
                    src = src.Where(b => b.Name.Contains(q.Name.Trim()));

                if (!string.IsNullOrWhiteSpace(q.Slug))
                    src = src.Where(b => b.Slug.Contains(q.Slug.Trim()));

                if (q.CreatedFrom.HasValue)
                    src = src.Where(b => b.CreatedAt >= q.CreatedFrom.Value);

                if (q.CreatedTo.HasValue)
                {
                    var toDate = q.CreatedTo.Value.TimeOfDay.TotalSeconds == 0
                        ? q.CreatedTo.Value.Date.AddDays(1).AddTicks(-1)
                        : q.CreatedTo.Value;
                    src = src.Where(b => b.CreatedAt <= toDate);
                }

                var total = await src.LongCountAsync(ct);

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

                bool isAsc = sortDirection == "asc";

                src = sortField switch
                {
                    "name" => isAsc ? src.OrderBy(b => b.Name) : src.OrderByDescending(b => b.Name),
                    "slug" => isAsc ? src.OrderBy(b => b.Slug) : src.OrderByDescending(b => b.Slug),
                    "id" or "brandid" => isAsc ? src.OrderBy(b => b.BrandId) : src.OrderByDescending(b => b.BrandId),
                    _ => isAsc ? src.OrderBy(b => b.CreatedAt) : src.OrderByDescending(b => b.CreatedAt),
                };

                var page = Math.Max(1, q.Page);
                var size = Math.Clamp(q.Size, 1, 100);

                var items = await src
                    .Skip((page - 1) * size)
                    .Take(size)
                    .Select(b => new BrandDto(b.BrandId, b.Name, b.Slug, b.CreatedAt))
                    .ToListAsync(ct);

                return new Response(items, page, size, total);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/brands", async (
                    [FromQuery] string? keyword,
                    [FromQuery] string? name,
                    [FromQuery] string? slug,
                    [FromQuery] DateTime? createdFrom,
                    [FromQuery] DateTime? createdTo,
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
                        keyword,
                        effectivePage,
                        effectiveSize,
                        name,
                        slug,
                        createdFrom,
                        createdTo,
                        effectiveSort,
                        sortDir
                    );
                    var res = await mediator.Send(query, ct);
                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("ListBrands")
                .WithTags("Brands")
                .AllowAnonymous();
            }
        }
    }
}
