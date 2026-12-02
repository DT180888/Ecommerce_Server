using ECommerce_API.Common.Models;
using ECommerce_Application.Common.Interfaces;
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
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;

namespace ECommerce_API.Modules.Marketing.Features.Promotions
{
    public static class ListPromotions
    {
        public sealed record Response(IEnumerable<PromotionDto> Items, int Page, int Size, long Total);

        public sealed record Query(
            int PageNumber = 1,
            int PageSize = 10,
            string? Search = null,
            string? Code = null,
            string? Name = null,
            byte? Type = null,
            bool? IsActive = null,
            byte? Scope = null,
            DateTime? StartsFrom = null,
            DateTime? StartsTo = null,
            DateTime? EndsFrom = null,
            DateTime? EndsTo = null,
            string? SortBy = null,
            string? SortDir = null
        ) : IRequest<Response>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, Response>
        {
            public async Task<Response> Handle(Query q, CancellationToken ct)
            {
                var query = db.Promotions.AsNoTracking().AsQueryable();

                // Column Filter: Code
                if (!string.IsNullOrWhiteSpace(q.Code))
                {
                    var code = q.Code.Trim().ToLower();
                    query = query.Where(x => x.Code != null && x.Code.ToLower().Contains(code));
                }

                // Column Filter: Name
                if (!string.IsNullOrWhiteSpace(q.Name))
                {
                    var name = q.Name.Trim().ToLower();
                    query = query.Where(x => x.Name.ToLower().Contains(name));
                }

                // Column Filter: Type
                if (q.Type.HasValue)
                {
                    query = query.Where(x => x.Type == q.Type.Value);
                }

                // Column Filter: IsActive
                if (q.IsActive.HasValue)
                {
                    query = query.Where(x => x.IsActive == q.IsActive.Value);
                }

                // Column Filter: Scope
                if (q.Scope.HasValue)
                {
                    query = query.Where(x => x.Scope == q.Scope.Value);
                }

                // Column Filter: StartsAt Date Range
                if (q.StartsFrom.HasValue)
                {
                    query = query.Where(x => x.StartsAt >= q.StartsFrom.Value);
                }
                if (q.StartsTo.HasValue)
                {
                    var toDate = q.StartsTo.Value.TimeOfDay.TotalSeconds == 0
                        ? q.StartsTo.Value.Date.AddDays(1).AddTicks(-1)
                        : q.StartsTo.Value;
                    query = query.Where(x => x.StartsAt <= toDate);
                }

                // Column Filter: EndsAt Date Range
                if (q.EndsFrom.HasValue)
                {
                    query = query.Where(x => x.EndsAt >= q.EndsFrom.Value);
                }
                if (q.EndsTo.HasValue)
                {
                    var toDate = q.EndsTo.Value.TimeOfDay.TotalSeconds == 0
                        ? q.EndsTo.Value.Date.AddDays(1).AddTicks(-1)
                        : q.EndsTo.Value;
                    query = query.Where(x => x.EndsAt <= toDate);
                }

                // Global Search Keyword
                if (!string.IsNullOrEmpty(q.Search))
                {
                    var s = q.Search.Trim().ToLower();
                    query = query.Where(x => x.Name.ToLower().Contains(s) || (x.Code != null && x.Code.ToLower().Contains(s)));
                }

                // Column Sorting
                var sortField = (q.SortBy ?? "id").ToLowerInvariant();
                var sortDirection = (q.SortDir ?? "desc").ToLowerInvariant();

                if (sortField.EndsWith("_asc")) { sortDirection = "asc"; sortField = sortField[..^4]; }
                else if (sortField.EndsWith("_desc")) { sortDirection = "desc"; sortField = sortField[..^5]; }

                bool isAsc = sortDirection == "asc";

                query = sortField switch
                {
                    "id" or "promotionid" => isAsc ? query.OrderBy(x => x.PromotionId) : query.OrderByDescending(x => x.PromotionId),
                    "name" => isAsc ? query.OrderBy(x => x.Name) : query.OrderByDescending(x => x.Name),
                    "code" => isAsc ? query.OrderBy(x => x.Code) : query.OrderByDescending(x => x.Code),
                    "type" => isAsc ? query.OrderBy(x => x.Type) : query.OrderByDescending(x => x.Type),
                    "value" => isAsc ? query.OrderBy(x => x.Value) : query.OrderByDescending(x => x.Value),
                    "time" or "starts" or "startsat" => isAsc ? query.OrderBy(x => x.StartsAt) : query.OrderByDescending(x => x.StartsAt),
                    "ends" or "endsat" => isAsc ? query.OrderBy(x => x.EndsAt) : query.OrderByDescending(x => x.EndsAt),
                    "redemptions" or "redemptionscount" => isAsc ? query.OrderBy(x => x.RedemptionsCount) : query.OrderByDescending(x => x.RedemptionsCount),
                    "status" or "isactive" => isAsc ? query.OrderBy(x => x.IsActive) : query.OrderByDescending(x => x.IsActive),
                    _ => isAsc ? query.OrderBy(x => x.PromotionId) : query.OrderByDescending(x => x.PromotionId),
                };

                var totalCount = await query.CountAsync(ct);
                var page = Math.Max(1, q.PageNumber);
                var pageSize = Math.Clamp(q.PageSize, 1, 100);

                var items = await query
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync(ct);

                var promoIds = items.Select(x => x.PromotionId).ToList();
                var catMap = (await db.PromotionCategories
                    .AsNoTracking()
                    .Where(x => promoIds.Contains(x.PromotionId))
                    .ToListAsync(ct))
                    .GroupBy(x => x.PromotionId)
                    .ToDictionary(g => g.Key, g => g.Select(x => x.CategoryId).ToList());
                var prodMap = (await db.PromotionProducts
                    .AsNoTracking()
                    .Where(x => promoIds.Contains(x.PromotionId))
                    .ToListAsync(ct))
                    .GroupBy(x => x.PromotionId)
                    .ToDictionary(g => g.Key, g => g.Select(x => x.ProductId).ToList());

                var dtos = items.Select(p => new PromotionDto(
                    p.PromotionId, p.Code, p.Name, p.Type, p.Value, p.StartsAt, p.EndsAt,
                    p.IsActive, p.MaxRedemptions, p.RedemptionsCount,
                    catMap.TryGetValue(p.PromotionId, out var cIds) ? cIds : Enumerable.Empty<int>(),
                    prodMap.TryGetValue(p.PromotionId, out var pIds) ? pIds : Enumerable.Empty<long>(),
                    p.Scope, p.MinOrderAmount, p.MaxDiscountAmount
                )).ToList();

                return new Response(dtos, page, pageSize, totalCount);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/promotions", async (
                    int? pageNumber,
                    int? page,
                    int? pageSize,
                    int? size,
                    string? search,
                    string? code,
                    string? name,
                    byte? type,
                    bool? isActive,
                    byte? scope,
                    DateTime? startsFrom,
                    DateTime? startsTo,
                    DateTime? endsFrom,
                    DateTime? endsTo,
                    string? sortBy,
                    string? sort,
                    string? sortDir,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var effectivePage = Math.Max(1, page ?? pageNumber ?? 1);
                    var effectiveSize = Math.Clamp(size ?? pageSize ?? 10, 1, 100);
                    var effectiveSort = sortBy ?? sort;

                    var result = await mediator.Send(new Query(
                        effectivePage,
                        effectiveSize,
                        search,
                        code,
                        name,
                        type,
                        isActive,
                        scope,
                        startsFrom,
                        startsTo,
                        endsFrom,
                        endsTo,
                        effectiveSort,
                        sortDir
                    ), ct);
                    return Results.Ok(ApiResponse.Success(result));
                })
                .WithName("ListPromotions")
                .WithTags("Promotions")
                .RequireAuthorization(Permissions.Promotions.View);
            }
        }
    }
}
