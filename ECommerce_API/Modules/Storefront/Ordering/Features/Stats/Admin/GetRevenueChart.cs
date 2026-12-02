using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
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

namespace ECommerce_API.Modules.Ordering.Features.Stats
{
    public static class GetRevenueChart
    {
        public sealed record RevenuePoint(string Date, long RevenueMinor, long OrdersCount);

        public sealed record Query(
            DateTime? From = null,
            DateTime? To = null,
            int? Days = null,
            string? Interval = "auto"
        ) : IRequest<List<RevenuePoint>>;

        private sealed record OrderStatRecord(DateTime CreatedAt, long TotalMinor);

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, List<RevenuePoint>>
        {
            public async Task<List<RevenuePoint>> Handle(Query q, CancellationToken ct)
            {
                var (start, end, duration) = StatsDateRange.Resolve(q.From, q.To);

                // Backward compatibility: If days is passed and from is null
                if (q.Days.HasValue && !q.From.HasValue)
                {
                    var days = q.Days.Value <= 0 ? 30 : q.Days.Value;
                    end = DateTime.UtcNow;
                    start = end.AddDays(-days);
                    duration = end - start;
                }

                var interval = q.Interval?.Trim().ToLowerInvariant() ?? "auto";
                if (interval != "day" && interval != "week" && interval != "month")
                {
                    if (duration.TotalDays <= 31)
                        interval = "day";
                    else if (duration.TotalDays <= 180)
                        interval = "week";
                    else
                        interval = "month";
                }

                var paidStatuses = new byte[] {
                    (byte)OrderStatus.Paid,
                    (byte)OrderStatus.Processing,
                    (byte)OrderStatus.Shipped,
                    (byte)OrderStatus.Completed,
                    (byte)OrderStatus.Delivered
                };

                var orders = await db.Orders
                    .AsNoTracking()
                    .Where(o => paidStatuses.Contains(o.Status) && o.CreatedAt >= start && o.CreatedAt <= end)
                    .Select(o => new OrderStatRecord(o.CreatedAt, o.TotalMinor ?? 0))
                    .ToListAsync(ct);

                return interval switch
                {
                    "week" => GenerateWeeklyPoints(orders, start, end),
                    "month" => GenerateMonthlyPoints(orders, start, end),
                    _ => GenerateDailyPoints(orders, start, end)
                };
            }

            private static List<RevenuePoint> GenerateDailyPoints(
                List<OrderStatRecord> orders,
                DateTime start,
                DateTime end)
            {
                var points = orders
                    .GroupBy(o => o.CreatedAt.Date)
                    .ToDictionary(
                        g => g.Key.ToString("yyyy-MM-dd"),
                        g => new RevenuePoint(g.Key.ToString("yyyy-MM-dd"), g.Sum(x => x.TotalMinor), g.Count())
                    );

                var result = new List<RevenuePoint>();
                var current = start.Date;
                var final = end.Date;

                while (current <= final)
                {
                    var key = current.ToString("yyyy-MM-dd");
                    if (points.TryGetValue(key, out var pt))
                    {
                        result.Add(pt);
                    }
                    else
                    {
                        result.Add(new RevenuePoint(key, 0, 0));
                    }
                    current = current.AddDays(1);
                }

                return result;
            }

            private static List<RevenuePoint> GenerateWeeklyPoints(
                List<OrderStatRecord> orders,
                DateTime start,
                DateTime end)
            {
                static DateTime GetMonday(DateTime dt)
                {
                    var diff = (7 + (dt.DayOfWeek - DayOfWeek.Monday)) % 7;
                    return dt.Date.AddDays(-1 * diff);
                }

                var points = orders
                    .GroupBy(o => GetMonday(o.CreatedAt))
                    .ToDictionary(
                        g => g.Key.ToString("yyyy-MM-dd"),
                        g => new RevenuePoint(g.Key.ToString("yyyy-MM-dd"), g.Sum(x => x.TotalMinor), g.Count())
                    );

                var result = new List<RevenuePoint>();
                var currentMonday = GetMonday(start);
                var endMonday = GetMonday(end);

                while (currentMonday <= endMonday)
                {
                    var key = currentMonday.ToString("yyyy-MM-dd");
                    if (points.TryGetValue(key, out var pt))
                    {
                        result.Add(pt);
                    }
                    else
                    {
                        result.Add(new RevenuePoint(key, 0, 0));
                    }
                    currentMonday = currentMonday.AddDays(7);
                }

                return result;
            }

            private static List<RevenuePoint> GenerateMonthlyPoints(
                List<OrderStatRecord> orders,
                DateTime start,
                DateTime end)
            {
                var points = orders
                    .GroupBy(o => new { o.CreatedAt.Year, o.CreatedAt.Month })
                    .ToDictionary(
                        g => $"{g.Key.Year:D4}-{g.Key.Month:D2}",
                        g => new RevenuePoint($"{g.Key.Year:D4}-{g.Key.Month:D2}", g.Sum(x => x.TotalMinor), g.Count())
                    );

                var result = new List<RevenuePoint>();
                var current = new DateTime(start.Year, start.Month, 1);
                var final = new DateTime(end.Year, end.Month, 1);

                while (current <= final)
                {
                    var key = current.ToString("yyyy-MM");
                    if (points.TryGetValue(key, out var pt))
                    {
                        result.Add(pt);
                    }
                    else
                    {
                        result.Add(new RevenuePoint(key, 0, 0));
                    }
                    current = current.AddMonths(1);
                }

                return result;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/admin/stats/revenue-chart", async (
                    [FromQuery] DateTime? from,
                    [FromQuery] DateTime? to,
                    [FromQuery] int? days,
                    [FromQuery] string? interval,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var res = await mediator.Send(new Query(from, to, days, interval), ct);
                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("GetRevenueChart")
                .WithTags("Stats")
                .RequireAnyPermission(Permissions.Dashboard.View, Permissions.Reports.View);
            }
        }
    }
}
