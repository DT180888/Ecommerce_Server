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
    public static class GetTopSellingProducts
    {
        public sealed record TopSellingDto(
            long SkuId,
            string ProductName,
            string? SkuName,
            int TotalQuantitySold,
            long TotalRevenueMinor
        );

        public sealed record Query(
            DateTime? From = null,
            DateTime? To = null,
            int Limit = 5
        ) : IRequest<List<TopSellingDto>>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, List<TopSellingDto>>
        {
            public async Task<List<TopSellingDto>> Handle(Query q, CancellationToken ct)
            {
                var limit = q.Limit <= 0 ? 5 : q.Limit;
                var (start, end, _) = StatsDateRange.Resolve(q.From, q.To);

                var paidStatuses = new byte[] {
                    (byte)OrderStatus.Paid,
                    (byte)OrderStatus.Processing,
                    (byte)OrderStatus.Shipped,
                    (byte)OrderStatus.Completed,
                    (byte)OrderStatus.Delivered
                };

                var rawData = await db.OrderItems
                    .AsNoTracking()
                    .Where(oi => paidStatuses.Contains(oi.Order.Status)
                              && oi.Order.CreatedAt >= start
                              && oi.Order.CreatedAt <= end)
                    .GroupBy(oi => new { oi.SkuId, oi.ProductName, oi.SkuName })
                    .Select(g => new 
                    {
                        SkuId = g.Key.SkuId,
                        ProductName = g.Key.ProductName,
                        SkuName = g.Key.SkuName,
                        TotalQuantitySold = g.Sum(oi => oi.Qty),
                        TotalRevenueMinor = g.Sum(oi => oi.LineTotalMinor ?? 0)
                    })
                    .OrderByDescending(x => x.TotalQuantitySold)
                    .Take(limit)
                    .ToListAsync(ct);

                var result = rawData.Select(x => new TopSellingDto(
                    x.SkuId,
                    x.ProductName,
                    x.SkuName,
                    x.TotalQuantitySold,
                    x.TotalRevenueMinor
                )).ToList();

                return result;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/admin/stats/top-selling", async (
                    [FromQuery] DateTime? from,
                    [FromQuery] DateTime? to,
                    [FromQuery] int? limit,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var res = await mediator.Send(new Query(from, to, limit ?? 5), ct);
                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("GetTopSellingProducts")
                .WithTags("Stats")
                .RequireAuthorization(Permissions.Dashboard.View);
            }
        }
    }
}
