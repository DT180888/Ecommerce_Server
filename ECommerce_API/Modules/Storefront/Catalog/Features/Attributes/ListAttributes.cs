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

namespace ECommerce_API.Modules.Catalog.Features.Attributes
{
    public static class ListAttributes
    {
        public sealed record AttributeItem(
            int AttributeId,
            string Name,
            string Slug,
            byte DataType,
            string? Unit,
            bool IsFilterable,
            bool IsVariant,
            DateTime CreatedAt
        );

        public sealed record Response(
            IEnumerable<AttributeItem> Items,
            int Page,
            int Size,
            long Total
        );

        public sealed record Query(
            string? Keyword = null,
            int Page = 1,
            int Size = 20,
            string? Name = null,
            string? Slug = null,
            byte? DataType = null,
            string? Unit = null,
            bool? IsFilterable = null,
            bool? IsVariant = null,
            DateTime? CreatedFrom = null,
            DateTime? CreatedTo = null,
            string? SortBy = null,
            string? SortDir = null
        ) : IRequest<Response>;

        internal sealed class Handler(IApplicationDbContext db)
            : IRequestHandler<Query, Response>
        {
            public async Task<Response> Handle(Query q, CancellationToken ct)
            {
                var src = db.AttributeDefinitions.Where(a => !a.IsDeleted);

                if (!string.IsNullOrWhiteSpace(q.Name))
                    src = src.Where(a => a.Name.Contains(q.Name.Trim()));

                if (!string.IsNullOrWhiteSpace(q.Slug))
                    src = src.Where(a => a.Slug.Contains(q.Slug.Trim()));

                if (!string.IsNullOrWhiteSpace(q.Unit))
                    src = src.Where(a => a.Unit != null && a.Unit.Contains(q.Unit.Trim()));

                if (q.DataType.HasValue)
                    src = src.Where(a => (byte)a.DataType == q.DataType.Value);

                if (q.IsFilterable.HasValue)
                    src = src.Where(a => a.IsFilterable == q.IsFilterable.Value);

                if (q.IsVariant.HasValue)
                    src = src.Where(a => a.IsVariant == q.IsVariant.Value);

                if (q.CreatedFrom.HasValue)
                    src = src.Where(a => a.CreatedAt >= q.CreatedFrom.Value);

                if (q.CreatedTo.HasValue)
                {
                    var toDate = q.CreatedTo.Value.TimeOfDay.TotalSeconds == 0
                        ? q.CreatedTo.Value.Date.AddDays(1).AddTicks(-1)
                        : q.CreatedTo.Value;
                    src = src.Where(a => a.CreatedAt <= toDate);
                }

                if (!string.IsNullOrWhiteSpace(q.Keyword))
                    src = src.Where(a => a.Name.Contains(q.Keyword) || a.Slug.Contains(q.Keyword));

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
                    "id" or "attributeid" => isAsc ? src.OrderBy(a => a.AttributeId) : src.OrderByDescending(a => a.AttributeId),
                    "name" => isAsc ? src.OrderBy(a => a.Name) : src.OrderByDescending(a => a.Name),
                    "slug" => isAsc ? src.OrderBy(a => a.Slug) : src.OrderByDescending(a => a.Slug),
                    "unit" => isAsc ? src.OrderBy(a => a.Unit) : src.OrderByDescending(a => a.Unit),
                    "datatype" => isAsc ? src.OrderBy(a => a.DataType) : src.OrderByDescending(a => a.DataType),
                    "isvariant" => isAsc ? src.OrderBy(a => a.IsVariant) : src.OrderByDescending(a => a.IsVariant),
                    "isfilterable" => isAsc ? src.OrderBy(a => a.IsFilterable) : src.OrderByDescending(a => a.IsFilterable),
                    _ => isAsc ? src.OrderBy(a => a.CreatedAt) : src.OrderByDescending(a => a.CreatedAt),
                };

                var items = await src
                    .Skip((safePage - 1) * safeSize)
                    .Take(safeSize)
                    .Select(a => new AttributeItem(
                        a.AttributeId,
                        a.Name,
                        a.Slug,
                        (byte)a.DataType,
                        a.Unit,
                        a.IsFilterable,
                        a.IsVariant,
                        a.CreatedAt
                    ))
                    .ToListAsync(ct);

                return new Response(items, safePage, safeSize, total);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/attributes", async (
                    [FromQuery] string? keyword,
                    [FromQuery] string? name,
                    [FromQuery] string? slug,
                    [FromQuery] byte? dataType,
                    [FromQuery] string? unit,
                    [FromQuery] bool? isFilterable,
                    [FromQuery] bool? isVariant,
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
                        dataType,
                        unit,
                        isFilterable,
                        isVariant,
                        createdFrom,
                        createdTo,
                        effectiveSort,
                        sortDir
                    );
                    var res = await mediator.Send(query, ct);
                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("ListAttributes")
                .WithTags("Attributes")
                .AllowAnonymous();
            }
        }
    }
}
