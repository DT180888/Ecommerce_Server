using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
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

namespace ECommerce_API.Modules.Ordering.Features.Orders.Admin
{
    public static class ListAdminOrders
    {
        public sealed record Response(IEnumerable<OrderDto> Items, int Page, int Size, long Total);

        public sealed record OrderDto(
            long OrderId,
            string OrderNumber,
            byte Status,
            long? TotalMinor,
            string? Email,
            string? UserId,
            string? CustomerName,
            DateTime CreatedAt,
            int ItemCount
        );

        public sealed record Query(
            byte? Status = null,
            string? Statuses = null,
            string? Keyword = null,
            string? OrderNumber = null,
            string? Email = null,
            string? CustomerName = null,
            string? UserId = null,
            long? MinTotal = null,
            long? MaxTotal = null,
            DateTime? CreatedFrom = null,
            DateTime? CreatedTo = null,
            int Page = 1,
            int Size = 20,
            string? SortBy = null,
            string? SortDir = null
        ) : IRequest<Response>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, Response>
        {
            public async Task<Response> Handle(Query q, CancellationToken ct)
            {
                IQueryable<ECommerce_Domain.Entities.Order> src = db.Orders
                    .AsNoTracking()
                    .Include(o => o.ShipToAddress)
                    .Include(o => o.BillToAddress);

                // In-Header Column Filter: OrderNumber
                if (!string.IsNullOrWhiteSpace(q.OrderNumber))
                {
                    var num = q.OrderNumber.Trim();
                    src = src.Where(o => o.OrderNumber.Contains(num));
                }

                // In-Header Column Filter: Email
                if (!string.IsNullOrWhiteSpace(q.Email))
                {
                    var em = q.Email.Trim();
                    src = src.Where(o => o.Email != null && o.Email.Contains(em));
                }

                // In-Header Column Filter: Customer Name
                if (!string.IsNullOrWhiteSpace(q.CustomerName))
                {
                    var cn = q.CustomerName.Trim();
                    src = src.Where(o =>
                        (o.ShipToAddress != null && o.ShipToAddress.RecipientName.Contains(cn)) ||
                        (o.BillToAddress != null && o.BillToAddress.RecipientName.Contains(cn))
                    );
                }

                // In-Header Column Filter: UserId
                if (!string.IsNullOrWhiteSpace(q.UserId))
                {
                    var uid = q.UserId.Trim();
                    src = src.Where(o => o.UserId == uid);
                }

                // In-Header Column Filter: Status / Statuses
                if (q.Status.HasValue)
                {
                    src = src.Where(o => o.Status == q.Status.Value);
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
                        src = src.Where(o => stList.Contains(o.Status));
                    }
                }

                // General Keyword Search
                if (!string.IsNullOrWhiteSpace(q.Keyword))
                {
                    var kw = q.Keyword.Trim();
                    src = src.Where(o =>
                        o.OrderNumber.Contains(kw) ||
                        (o.Email != null && o.Email.Contains(kw)) ||
                        (o.ShipToAddress != null && o.ShipToAddress.RecipientName.Contains(kw)) ||
                        (o.BillToAddress != null && o.BillToAddress.RecipientName.Contains(kw))
                    );
                }

                // In-Header Column Filter: Total Range
                if (q.MinTotal.HasValue)
                {
                    src = src.Where(o => (o.TotalMinor ?? 0) >= q.MinTotal.Value);
                }

                if (q.MaxTotal.HasValue)
                {
                    src = src.Where(o => (o.TotalMinor ?? 0) <= q.MaxTotal.Value);
                }

                // In-Header Column Filter: CreatedAt Date Range
                if (q.CreatedFrom.HasValue)
                {
                    src = src.Where(o => o.CreatedAt >= q.CreatedFrom.Value);
                }

                if (q.CreatedTo.HasValue)
                {
                    var toDate = q.CreatedTo.Value.TimeOfDay.TotalSeconds == 0
                        ? q.CreatedTo.Value.Date.AddDays(1).AddTicks(-1)
                        : q.CreatedTo.Value;
                    src = src.Where(o => o.CreatedAt <= toDate);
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
                    "ordernumber" => isAsc ? src.OrderBy(o => o.OrderNumber) : src.OrderByDescending(o => o.OrderNumber),
                    "email" => isAsc ? src.OrderBy(o => o.Email) : src.OrderByDescending(o => o.Email),
                    "customer" or "customername" => isAsc
                        ? src.OrderBy(o => o.ShipToAddress != null ? o.ShipToAddress.RecipientName : (o.BillToAddress != null ? o.BillToAddress.RecipientName : ""))
                        : src.OrderByDescending(o => o.ShipToAddress != null ? o.ShipToAddress.RecipientName : (o.BillToAddress != null ? o.BillToAddress.RecipientName : "")),
                    "total" or "totalminor" => isAsc ? src.OrderBy(o => o.TotalMinor ?? 0) : src.OrderByDescending(o => o.TotalMinor ?? 0),
                    "status" => isAsc ? src.OrderBy(o => o.Status) : src.OrderByDescending(o => o.Status),
                    "items" or "itemcount" => isAsc ? src.OrderBy(o => o.OrderItems.Count) : src.OrderByDescending(o => o.OrderItems.Count),
                    "created" or "createdat" or _ => isAsc ? src.OrderBy(o => o.CreatedAt) : src.OrderByDescending(o => o.CreatedAt),
                };

                var total = await src.LongCountAsync(ct);

                var page = Math.Max(1, q.Page);
                var size = Math.Clamp(q.Size, 1, 100);

                var items = await src
                    .Skip((page - 1) * size)
                    .Take(size)
                    .Select(o => new OrderDto(
                        o.OrderId,
                        o.OrderNumber,
                        o.Status,
                        o.TotalMinor,
                        o.Email,
                        o.UserId,
                        o.ShipToAddress != null ? o.ShipToAddress.RecipientName : (o.BillToAddress != null ? o.BillToAddress.RecipientName : null),
                        o.CreatedAt,
                        o.OrderItems.Count
                    ))
                    .ToListAsync(ct);

                return new Response(items, page, size, total);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/admin/orders", async (
                    [FromQuery] byte? status,
                    [FromQuery] string? statuses,
                    [FromQuery] string? keyword,
                    [FromQuery] string? orderNumber,
                    [FromQuery] string? email,
                    [FromQuery] string? customerName,
                    [FromQuery] string? userId,
                    [FromQuery] long? minTotal,
                    [FromQuery] long? maxTotal,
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
                        status,
                        statuses,
                        keyword,
                        orderNumber,
                        email,
                        customerName,
                        userId,
                        minTotal,
                        maxTotal,
                        createdFrom,
                        createdTo,
                        effectivePage,
                        effectiveSize,
                        effectiveSort,
                        sortDir
                    );
                    var res = await mediator.Send(query, ct);
                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("ListAdminOrders")
                .WithTags("Admin Orders")
                .RequireAuthorization(Permissions.Orders.View);
            }
        }
    }
}
