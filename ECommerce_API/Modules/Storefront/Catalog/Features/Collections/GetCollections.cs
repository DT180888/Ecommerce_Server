using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Models;
using ECommerce_Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Features.Collections
{
    public static class GetCollections
    {
        public sealed record Response(IEnumerable<CollectionDto> Items, int Page, int Size, long Total);

        public sealed record CollectionDto(
            int Id,
            string Name,
            string Slug,
            string? Description,
            string? CoverImageUrl,
            bool IsActive
        );

        public sealed record Query(
            bool? IsActive = null,
            int Page = 1,
            int Size = 20,
            string? Keyword = null,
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
                var src = db.Collections.AsNoTracking().AsQueryable();

                if (!string.IsNullOrWhiteSpace(q.Name))
                {
                    var n = q.Name.Trim().ToLower();
                    src = src.Where(x => x.Name.ToLower().Contains(n));
                }

                if (!string.IsNullOrWhiteSpace(q.Slug))
                {
                    var sl = q.Slug.Trim().ToLower();
                    src = src.Where(x => x.Slug.ToLower().Contains(sl));
                }

                if (q.IsActive.HasValue)
                {
                    src = src.Where(x => x.IsActive == q.IsActive.Value);
                }

                if (q.CreatedFrom.HasValue)
                {
                    src = src.Where(x => x.CreatedAt >= q.CreatedFrom.Value);
                }
                if (q.CreatedTo.HasValue)
                {
                    var toDate = q.CreatedTo.Value.TimeOfDay.TotalSeconds == 0
                        ? q.CreatedTo.Value.Date.AddDays(1).AddTicks(-1)
                        : q.CreatedTo.Value;
                    src = src.Where(x => x.CreatedAt <= toDate);
                }

                if (!string.IsNullOrWhiteSpace(q.Keyword))
                {
                    var kw = q.Keyword.Trim().ToLower();
                    src = src.Where(x => x.Name.ToLower().Contains(kw) || x.Slug.ToLower().Contains(kw) || (x.Description != null && x.Description.ToLower().Contains(kw)));
                }

                var total = await src.LongCountAsync(ct);

                var safePage = Math.Max(1, q.Page);
                var safeSize = Math.Clamp(q.Size, 1, 100);

                var sortField = (q.SortBy ?? "created").ToLowerInvariant();
                var sortDirection = (q.SortDir ?? "desc").ToLowerInvariant();

                if (sortField.EndsWith("_asc")) { sortDirection = "asc"; sortField = sortField[..^4]; }
                else if (sortField.EndsWith("_desc")) { sortDirection = "desc"; sortField = sortField[..^5]; }

                bool isAsc = sortDirection == "asc";

                src = sortField switch
                {
                    "name" => isAsc ? src.OrderBy(x => x.Name) : src.OrderByDescending(x => x.Name),
                    "slug" => isAsc ? src.OrderBy(x => x.Slug) : src.OrderByDescending(x => x.Slug),
                    "status" or "isactive" => isAsc ? src.OrderBy(x => x.IsActive) : src.OrderByDescending(x => x.IsActive),
                    "id" or "collectionid" => isAsc ? src.OrderBy(x => x.Id) : src.OrderByDescending(x => x.Id),
                    _ => isAsc ? src.OrderBy(x => x.CreatedAt) : src.OrderByDescending(x => x.CreatedAt),
                };

                var items = await src
                    .Skip((safePage - 1) * safeSize)
                    .Take(safeSize)
                    .Select(x => new CollectionDto(
                        x.Id,
                        x.Name,
                        x.Slug,
                        x.Description,
                        x.CoverImageUrl,
                        x.IsActive
                    ))
                    .ToListAsync(ct);

                return new Response(items, safePage, safeSize, total);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/collections", async (
                    bool? isActive,
                    string? keyword,
                    string? name,
                    string? slug,
                    DateTime? createdFrom,
                    DateTime? createdTo,
                    string? sortBy,
                    string? sort,
                    string? sortDir,
                    int? page,
                    int? size,
                    int? pageSize,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var effectivePage = Math.Max(1, page ?? 1);
                    var effectiveSize = Math.Clamp(size ?? pageSize ?? 20, 1, 100);
                    var effectiveSort = sortBy ?? sort;

                    var res = await mediator.Send(new Query(
                        isActive,
                        effectivePage,
                        effectiveSize,
                        keyword,
                        name,
                        slug,
                        createdFrom,
                        createdTo,
                        effectiveSort,
                        sortDir
                    ), ct);
                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("GetCollections")
                .WithTags("Collections")
                .AllowAnonymous();
            }
        }
    }
}
