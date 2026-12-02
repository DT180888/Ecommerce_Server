using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Models;
using ECommerce_API.Common.Security;
using ECommerce_API.Modules.Ordering.Features.Reports.Common;
using ECommerce_API.Modules.Ordering.Features.Stats;
using ECommerce_Domain.Enums;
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

namespace ECommerce_API.Modules.Ordering.Features.Reports.Sales
{
    public static class GetSalesByBrandReport
    {
        public sealed record BrandSalesItem(
            int? BrandId,
            string BrandName,
            int TotalOrdersCount,
            int TotalQuantitySold,
            long TotalRevenueMinor,
            double ContributionPercentage
        );

        public sealed record SummaryDto(
            long TotalRevenueMinor,
            int TotalQuantitySold,
            int TotalBrandsCount
        );

        public sealed record Response(
            IReadOnlyList<BrandSalesItem> Items,
            SummaryDto Summary,
            int Page,
            int PageSize,
            long Total
        );

        public sealed record Query(
            DateTime? From = null,
            DateTime? To = null,
            string? Keyword = null,
            string? SortBy = "revenue",
            string? SortDirection = "desc",
            int Page = 1,
            int PageSize = 20,
            bool IsExport = false
        ) : IRequest<Response>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, Response>
        {
            public async Task<Response> Handle(Query q, CancellationToken ct)
            {
                var (start, end, _) = StatsDateRange.Resolve(q.From, q.To);
                var page = q.Page <= 0 ? 1 : q.Page;
                var maxPageSize = q.IsExport ? 10000 : 100;
                var pageSize = q.PageSize <= 0 ? 20 : (q.PageSize > maxPageSize ? maxPageSize : q.PageSize);

                var paidStatuses = new byte[] {
                    (byte)OrderStatus.Paid,
                    (byte)OrderStatus.Processing,
                    (byte)OrderStatus.Shipped,
                    (byte)OrderStatus.Completed,
                    (byte)OrderStatus.Delivered
                };

                var orderItemsBase = db.OrderItems
                    .AsNoTracking()
                    .Where(oi => paidStatuses.Contains(oi.Order.Status)
                              && oi.Order.CreatedAt >= start
                              && oi.Order.CreatedAt <= end);

                var totalPeriodRevenue = await orderItemsBase.SumAsync(oi => oi.LineTotalMinor ?? 0, ct);
                var totalPeriodQuantity = await orderItemsBase.SumAsync(oi => oi.Qty, ct);

                var rawBrandItems = await orderItemsBase
                    .Select(oi => new
                    {
                        BrandId = oi.Sku.Product.BrandId,
                        BrandName = oi.Sku.Product.Brand != null ? oi.Sku.Product.Brand.Name : "Khác (Không nhãn)",
                        oi.Qty,
                        LineTotalMinor = oi.LineTotalMinor ?? 0,
                        oi.OrderId
                    })
                    .ToListAsync(ct);

                var grouped = rawBrandItems
                    .GroupBy(x => new { x.BrandId, x.BrandName })
                    .Select(g =>
                    {
                        var rev = g.Sum(x => x.LineTotalMinor);
                        var contrib = totalPeriodRevenue > 0
                            ? Math.Round(((double)rev / totalPeriodRevenue) * 100.0, 2)
                            : 0.0;

                        return new BrandSalesItem(
                            g.Key.BrandId,
                            g.Key.BrandName,
                            g.Select(x => x.OrderId).Distinct().Count(),
                            g.Sum(x => x.Qty),
                            rev,
                            contrib
                        );
                    });

                if (!string.IsNullOrWhiteSpace(q.Keyword))
                {
                    var kw = q.Keyword.Trim();
                    grouped = grouped.Where(x => x.BrandName.Contains(kw, StringComparison.OrdinalIgnoreCase));
                }

                var list = grouped.ToList();
                var totalCount = list.Count;

                var isAsc = string.Equals(q.SortDirection, "asc", StringComparison.OrdinalIgnoreCase);
                var sortBy = q.SortBy?.Trim().ToLowerInvariant() ?? "revenue";

                list = sortBy switch
                {
                    "name" => isAsc ? list.OrderBy(x => x.BrandName).ToList() : list.OrderByDescending(x => x.BrandName).ToList(),
                    "qty" => isAsc ? list.OrderBy(x => x.TotalQuantitySold).ToList() : list.OrderByDescending(x => x.TotalQuantitySold).ToList(),
                    "orders" => isAsc ? list.OrderBy(x => x.TotalOrdersCount).ToList() : list.OrderByDescending(x => x.TotalOrdersCount).ToList(),
                    _ => isAsc ? list.OrderBy(x => x.TotalRevenueMinor).ToList() : list.OrderByDescending(x => x.TotalRevenueMinor).ToList(),
                };

                var pagedItems = list
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                var summary = new SummaryDto(totalPeriodRevenue, totalPeriodQuantity, totalCount);

                return new Response(pagedItems, summary, page, pageSize, totalCount);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/admin/reports/sales-by-brand", async (
                    [FromQuery] DateTime? from,
                    [FromQuery] DateTime? to,
                    [FromQuery] string? keyword,
                    [FromQuery] string? sortBy,
                    [FromQuery] string? sortDirection,
                    [FromQuery] int? page,
                    [FromQuery] int? pageSize,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var query = new Query(
                        from,
                        to,
                        keyword,
                        sortBy ?? "revenue",
                        sortDirection ?? "desc",
                        page ?? 1,
                        pageSize ?? 20
                    );

                    var res = await mediator.Send(query, ct);
                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("GetSalesByBrandReport")
                .WithTags("Reports")
                .RequireAuthorization(Permissions.Reports.View);
            }
        }
    }
}

