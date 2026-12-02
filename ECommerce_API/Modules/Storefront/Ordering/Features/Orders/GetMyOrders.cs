using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_Application.Common.Interfaces;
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

namespace ECommerce_API.Modules.Ordering.Features.Orders
{
    public static class GetMyOrders
    {
        public sealed record Response(IEnumerable<OrderDto> Items, int Page, int Size, long Total);

        public sealed record OrderDto(
            long OrderId,
            string OrderNumber,
            byte Status,
            long? TotalMinor,
            DateTime CreatedAt,
            int ItemCount,
            string? FirstItemProductName,
            string? FirstItemImageUrl
        );

        public sealed record Query(string UserId, int Page = 1, int Size = 20) : IRequest<Response>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, Response>
        {
            public async Task<Response> Handle(Query q, CancellationToken ct)
            {
                var query = db.Orders
                    .AsNoTracking()
                    .Where(o => o.UserId == q.UserId);

                var total = await query.LongCountAsync(ct);

                var items = await query
                    .OrderByDescending(o => o.CreatedAt)
                    .Skip((q.Page - 1) * q.Size)
                    .Take(q.Size)
                    .Select(o => new OrderDto(
                        o.OrderId,
                        o.OrderNumber,
                        o.Status,
                        o.TotalMinor,
                        o.CreatedAt,
                        o.OrderItems.Count,
                        o.OrderItems.Select(oi => oi.ProductName).FirstOrDefault(),
                        o.OrderItems.SelectMany(oi => oi.Sku.Images).Select(img => img.Url).FirstOrDefault()
                    ))
                    .ToListAsync(ct);

                return new Response(items, q.Page, q.Size, total);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                var handler = async (
                    [FromQuery] int? page,
                    [FromQuery] int? size,
                    IUserContext userContext,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var userId = userContext.UserId;
                    if (string.IsNullOrEmpty(userId)) return Results.Unauthorized();

                    var query = new Query(userId, page ?? 1, size ?? 20);
                    var res = await mediator.Send(query, ct);
                    return Results.Ok(ApiResponse.Success(res));
                };

                app.MapGet("api/v1/me/orders", handler)
                    .WithName("GetMyOrders")
                    .WithTags("Me")
                    .RequireAuthorization();

                // Backward compatibility alias
                app.MapGet("api/v1/orders/me", handler)
                    .ExcludeFromDescription()
                    .RequireAuthorization();
            }
        }
    }
}
