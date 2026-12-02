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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Ordering.Features.Stats
{
    public static class GetAdminKpis
    {
        public sealed record Response(
            long TotalOrders,
            double OrdersGrowthPercent,
            long TotalRevenueMinor,
            double RevenueGrowthPercent,
            long AverageOrderValueMinor,
            double AverageOrderValueGrowthPercent,
            long TotalCustomers,
            double CustomersGrowthPercent,
            long PendingPaymentsCount,
            long TotalProducts
        );

        public sealed record Query(DateTime? From = null, DateTime? To = null) : IRequest<Response>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, Response>
        {
            public async Task<Response> Handle(Query q, CancellationToken ct)
            {
                var (start, end, _) = StatsDateRange.Resolve(q.From, q.To);
                var (prevStart, prevEnd) = StatsDateRange.ResolvePreviousPeriod(start, end);

                var paidStatuses = new byte[] {
                    (byte)OrderStatus.Paid,
                    (byte)OrderStatus.Processing,
                    (byte)OrderStatus.Shipped,
                    (byte)OrderStatus.Completed,
                    (byte)OrderStatus.Delivered
                };

                // Current Period
                var currentOrdersQuery = db.Orders
                    .AsNoTracking()
                    .Where(o => o.CreatedAt >= start && o.CreatedAt <= end);

                var totalOrders = await currentOrdersQuery
                    .LongCountAsync(o => o.Status != (byte)OrderStatus.Cancelled, ct);

                var paidOrders = await currentOrdersQuery
                    .Where(o => paidStatuses.Contains(o.Status))
                    .Select(o => new { TotalMinor = o.TotalMinor ?? 0 })
                    .ToListAsync(ct);

                var totalRevenue = paidOrders.Sum(o => o.TotalMinor);
                var paidOrdersCount = paidOrders.Count;
                var avgOrderValue = paidOrdersCount > 0 ? totalRevenue / paidOrdersCount : 0;

                var totalCustomers = await currentOrdersQuery
                    .Where(o => o.UserId != null)
                    .Select(o => o.UserId)
                    .Distinct()
                    .LongCountAsync(ct);

                // Previous Period
                var prevOrdersQuery = db.Orders
                    .AsNoTracking()
                    .Where(o => o.CreatedAt >= prevStart && o.CreatedAt < start);

                var prevTotalOrders = await prevOrdersQuery
                    .LongCountAsync(o => o.Status != (byte)OrderStatus.Cancelled, ct);

                var prevPaidOrders = await prevOrdersQuery
                    .Where(o => paidStatuses.Contains(o.Status))
                    .Select(o => new { TotalMinor = o.TotalMinor ?? 0 })
                    .ToListAsync(ct);

                var prevTotalRevenue = prevPaidOrders.Sum(o => o.TotalMinor);
                var prevPaidOrdersCount = prevPaidOrders.Count;
                var prevAvgOrderValue = prevPaidOrdersCount > 0 ? prevTotalRevenue / prevPaidOrdersCount : 0;

                var prevTotalCustomers = await prevOrdersQuery
                    .Where(o => o.UserId != null)
                    .Select(o => o.UserId)
                    .Distinct()
                    .LongCountAsync(ct);

                // Growth rates
                var ordersGrowth = StatsDateRange.CalculateGrowth(totalOrders, prevTotalOrders);
                var revenueGrowth = StatsDateRange.CalculateGrowth(totalRevenue, prevTotalRevenue);
                var aovGrowth = StatsDateRange.CalculateGrowth(avgOrderValue, prevAvgOrderValue);
                var customersGrowth = StatsDateRange.CalculateGrowth(totalCustomers, prevTotalCustomers);

                // Real-time snapshots (independent of date range)
                var pendingPayments = await db.Payments
                    .LongCountAsync(p => p.Status == (byte)PaymentStatus.Pending, ct);

                var totalProducts = await db.Products
                    .LongCountAsync(p => !p.IsDeleted, ct);

                return new Response(
                    totalOrders,
                    ordersGrowth,
                    totalRevenue,
                    revenueGrowth,
                    avgOrderValue,
                    aovGrowth,
                    totalCustomers,
                    customersGrowth,
                    pendingPayments,
                    totalProducts
                );
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/admin/stats/kpis", async (
                    [FromQuery] DateTime? from,
                    [FromQuery] DateTime? to,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var res = await mediator.Send(new Query(from, to), ct);
                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("GetAdminKpis")
                .WithTags("Stats")
                .RequireAnyPermission(Permissions.Dashboard.View, Permissions.Reports.View);
            }
        }
    }
}
