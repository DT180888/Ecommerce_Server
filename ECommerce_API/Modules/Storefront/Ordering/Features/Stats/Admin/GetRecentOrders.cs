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

namespace ECommerce_API.Modules.Ordering.Features.Stats
{
    public static class GetRecentOrders
    {
        public sealed record OrderDto(
            long OrderId,
            string OrderNumber,
            string? Email,
            byte Status,
            long? TotalMinor,
            DateTime CreatedAt
        );

        public sealed record Query(int Limit = 5) : IRequest<List<OrderDto>>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, List<OrderDto>>
        {
            public async Task<List<OrderDto>> Handle(Query q, CancellationToken ct)
            {
                var limit = q.Limit <= 0 ? 5 : q.Limit;

                var orders = await db.Orders
                    .AsNoTracking()
                    .OrderByDescending(o => o.CreatedAt)
                    .Take(limit)
                    .Select(o => new OrderDto(
                        o.OrderId,
                        o.OrderNumber,
                        o.Email,
                        o.Status,
                        o.TotalMinor,
                        o.CreatedAt
                    ))
                    .ToListAsync(ct);

                return orders;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/admin/stats/recent-orders", async (
                    [FromQuery] int? limit,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var res = await mediator.Send(new Query(limit ?? 5), ct);
                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("GetRecentOrders")
                .WithTags("Stats")
                .RequireAuthorization(Permissions.Dashboard.View);
            }
        }
    }
}
