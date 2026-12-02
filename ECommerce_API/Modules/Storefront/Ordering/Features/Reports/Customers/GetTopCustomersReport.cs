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

namespace ECommerce_API.Modules.Ordering.Features.Reports.Customers
{
    public static class GetTopCustomersReport
    {
        public sealed record CustomerReportItem(
            string UserId,
            string? FullName,
            string? Email,
            string? Phone,
            long PeriodSpendMinor,
            int PeriodOrdersCount,
            long AverageOrderValueMinor,
            DateTime FirstOrderDate,
            DateTime LastOrderDate,
            int DaysSinceLastOrder,
            string CustomerTier
        );

        public sealed record Query(
            DateTime? From = null,
            DateTime? To = null,
            string? Keyword = null,
            long? MinSpendMinor = null,
            string? SortBy = "totalSpend",
            string? SortDirection = "desc",
            int Page = 1,
            int PageSize = 20,
            bool IsExport = false
        ) : IRequest<PagedReportResponse<CustomerReportItem>>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, PagedReportResponse<CustomerReportItem>>
        {
            public async Task<PagedReportResponse<CustomerReportItem>> Handle(Query q, CancellationToken ct)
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

                var customerOrderAgg = db.Orders
                    .AsNoTracking()
                    .Where(o => o.UserId != null
                             && paidStatuses.Contains(o.Status)
                             && o.CreatedAt >= start
                             && o.CreatedAt <= end)
                    .GroupBy(o => o.UserId!)
                    .Select(g => new
                    {
                        UserId = g.Key,
                        Email = g.Max(o => o.Email),
                        PeriodSpendMinor = g.Sum(o => o.TotalMinor ?? 0),
                        PeriodOrdersCount = g.Count(),
                        FirstOrderDate = g.Min(o => o.CreatedAt),
                        LastOrderDate = g.Max(o => o.CreatedAt)
                    });

                if (q.MinSpendMinor.HasValue)
                {
                    customerOrderAgg = customerOrderAgg.Where(x => x.PeriodSpendMinor >= q.MinSpendMinor.Value);
                }

                var query = from c in customerOrderAgg
                            join p in db.UserProfiles.AsNoTracking() on c.UserId equals p.UserId into profiles
                            from prof in profiles.DefaultIfEmpty()
                            select new
                            {
                                c.UserId,
                                FullName = prof != null ? prof.FullName : null,
                                Phone = prof != null ? prof.Phone : null,
                                Email = c.Email,
                                c.PeriodSpendMinor,
                                c.PeriodOrdersCount,
                                AverageOrderValueMinor = c.PeriodOrdersCount > 0 ? c.PeriodSpendMinor / c.PeriodOrdersCount : 0,
                                c.FirstOrderDate,
                                c.LastOrderDate
                            };

                if (!string.IsNullOrWhiteSpace(q.Keyword))
                {
                    var kw = q.Keyword.Trim();
                    query = query.Where(x => (x.FullName != null && x.FullName.Contains(kw))
                                          || (x.Phone != null && x.Phone.Contains(kw))
                                          || (x.Email != null && x.Email.Contains(kw)));
                }

                var total = await query.LongCountAsync(ct);

                var isAsc = string.Equals(q.SortDirection, "asc", StringComparison.OrdinalIgnoreCase);
                var sortBy = q.SortBy?.Trim().ToLowerInvariant() ?? "totalspend";

                query = sortBy switch
                {
                    "orderscount" => isAsc ? query.OrderBy(x => x.PeriodOrdersCount) : query.OrderByDescending(x => x.PeriodOrdersCount),
                    "lastorderdate" => isAsc ? query.OrderBy(x => x.LastOrderDate) : query.OrderByDescending(x => x.LastOrderDate),
                    "aov" => isAsc ? query.OrderBy(x => x.AverageOrderValueMinor) : query.OrderByDescending(x => x.AverageOrderValueMinor),
                    _ => isAsc ? query.OrderBy(x => x.PeriodSpendMinor) : query.OrderByDescending(x => x.PeriodSpendMinor),
                };

                var pagedData = await query
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync(ct);

                var now = DateTime.UtcNow;
                var items = pagedData.Select(x =>
                {
                    var daysSinceLast = Math.Max(0, (int)(now.Date - x.LastOrderDate.Date).TotalDays);
                    var tier = ResolveCustomerTier(x.PeriodSpendMinor, x.PeriodOrdersCount);

                    return new CustomerReportItem(
                        x.UserId,
                        x.FullName,
                        x.Email,
                        x.Phone,
                        x.PeriodSpendMinor,
                        x.PeriodOrdersCount,
                        x.AverageOrderValueMinor,
                        x.FirstOrderDate,
                        x.LastOrderDate,
                        daysSinceLast,
                        tier
                    );
                }).ToList();

                return new PagedReportResponse<CustomerReportItem>(items, page, pageSize, total);
            }

            private static string ResolveCustomerTier(long spendMinor, int ordersCount)
            {
                // Minor units: 1 VND = 100 minor or direct currency minor
                // If >= 10,000,000 VND (1,000,000,000 minor)
                if (spendMinor >= 1_000_000_000L || ordersCount >= 10) return "VIP Diamond";
                if (spendMinor >= 500_000_000L || ordersCount >= 5) return "VIP Gold";
                if (spendMinor >= 200_000_000L || ordersCount >= 3) return "Silver";
                return "Standard";
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/admin/reports/customers", async (
                    [FromQuery] DateTime? from,
                    [FromQuery] DateTime? to,
                    [FromQuery] string? keyword,
                    [FromQuery] long? minSpendMinor,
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
                        minSpendMinor,
                        sortBy ?? "totalSpend",
                        sortDirection ?? "desc",
                        page ?? 1,
                        pageSize ?? 20
                    );

                    var res = await mediator.Send(query, ct);
                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("GetTopCustomersReport")
                .WithTags("Reports")
                .RequireAuthorization(Permissions.Reports.View);
            }
        }
    }
}

