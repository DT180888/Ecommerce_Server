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

namespace ECommerce_API.Modules.Ordering.Features.Reports.Marketing
{
    public static class GetPromotionRoiReport
    {
        public sealed record PromotionRoiItem(
            int PromotionId,
            string PromotionName,
            string PromotionCode,
            int RedemptionsCount,
            long TotalDiscountMinor,
            long DrivenRevenueMinor,
            double DiscountRatioPercent,
            double RevenueMultiplier
        );

        public sealed record SummaryDto(
            long TotalDiscountMinor,
            long TotalDrivenRevenueMinor,
            int TotalRedemptionsCount
        );

        public sealed record Response(
            IReadOnlyList<PromotionRoiItem> Items,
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

                var promoQuery = from op in db.OrderPromotions.AsNoTracking()
                                 join o in db.Orders.AsNoTracking() on op.OrderId equals o.OrderId
                                 where paidStatuses.Contains(o.Status)
                                    && o.CreatedAt >= start
                                    && o.CreatedAt <= end
                                 join p in db.Promotions.AsNoTracking() on op.PromotionId equals p.PromotionId
                                 select new
                                 {
                                     op.PromotionId,
                                     PromotionName = p.Name,
                                     PromotionCode = p.Code ?? o.AppliedCouponCode ?? "VOUCHER",
                                     op.DiscountMinor,
                                     OrderTotalMinor = o.TotalMinor ?? 0,
                                     o.OrderId
                                 };

                var rawData = await promoQuery.ToListAsync(ct);

                var grouped = rawData
                    .GroupBy(x => new { x.PromotionId, x.PromotionName, x.PromotionCode })
                    .Select(g =>
                    {
                        var redemptions = g.Count();
                        var discount = g.Sum(x => x.DiscountMinor);
                        var revenue = g.Sum(x => x.OrderTotalMinor);
                        var discountRatio = revenue > 0
                            ? Math.Round(((double)discount / revenue) * 100.0, 2)
                            : 0.0;
                        var multiplier = discount > 0
                            ? Math.Round((double)revenue / discount, 2)
                            : 0.0;

                        return new PromotionRoiItem(
                            g.Key.PromotionId,
                            g.Key.PromotionName,
                            g.Key.PromotionCode,
                            redemptions,
                            discount,
                            revenue,
                            discountRatio,
                            multiplier
                        );
                    });

                if (!string.IsNullOrWhiteSpace(q.Keyword))
                {
                    var kw = q.Keyword.Trim();
                    grouped = grouped.Where(x => x.PromotionName.Contains(kw, StringComparison.OrdinalIgnoreCase)
                                              || x.PromotionCode.Contains(kw, StringComparison.OrdinalIgnoreCase));
                }

                var list = grouped.ToList();
                var totalCount = list.Count;

                var isAsc = string.Equals(q.SortDirection, "asc", StringComparison.OrdinalIgnoreCase);
                var sortBy = q.SortBy?.Trim().ToLowerInvariant() ?? "revenue";

                list = sortBy switch
                {
                    "name" => isAsc ? list.OrderBy(x => x.PromotionName).ToList() : list.OrderByDescending(x => x.PromotionName).ToList(),
                    "redemptions" => isAsc ? list.OrderBy(x => x.RedemptionsCount).ToList() : list.OrderByDescending(x => x.RedemptionsCount).ToList(),
                    "discount" => isAsc ? list.OrderBy(x => x.TotalDiscountMinor).ToList() : list.OrderByDescending(x => x.TotalDiscountMinor).ToList(),
                    "roi" => isAsc ? list.OrderBy(x => x.RevenueMultiplier).ToList() : list.OrderByDescending(x => x.RevenueMultiplier).ToList(),
                    _ => isAsc ? list.OrderBy(x => x.DrivenRevenueMinor).ToList() : list.OrderByDescending(x => x.DrivenRevenueMinor).ToList(),
                };

                var pagedItems = list
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                var totalDiscount = list.Sum(x => x.TotalDiscountMinor);
                var totalDrivenRevenue = list.Sum(x => x.DrivenRevenueMinor);
                var totalRedemptions = list.Sum(x => x.RedemptionsCount);

                var summary = new SummaryDto(totalDiscount, totalDrivenRevenue, totalRedemptions);

                return new Response(pagedItems, summary, page, pageSize, totalCount);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/admin/reports/promotions-roi", async (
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
                .WithName("GetPromotionRoiReport")
                .WithTags("Reports")
                .RequireAuthorization(Permissions.Reports.View);
            }
        }
    }
}

