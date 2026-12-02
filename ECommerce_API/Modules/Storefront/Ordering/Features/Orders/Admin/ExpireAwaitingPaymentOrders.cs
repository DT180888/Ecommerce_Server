using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
using ECommerce_Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Ordering.Features.Orders.Admin
{
    public static class ExpireAwaitingPaymentOrders
    {
        public sealed record Command : IRequest<int>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command, int>
        {
            public async Task<int> Handle(Command c, CancellationToken ct)
            {
                var now = DateTime.UtcNow;

                var orders = await db.Orders
                    .Include(o => o.OrderItems)
                    .Where(o =>
                        o.Status == (byte)OrderStatus.AwaitingPayment &&
                        o.ExpiresAt != null &&
                        o.ExpiresAt <= now)
                    .ToListAsync(ct);

                if (orders.Count == 0) return 0;

                var skuIds = orders
                    .SelectMany(o => o.OrderItems)
                    .Select(i => i.SkuId)
                    .Distinct()
                    .ToList();

                var inventories = await db.Inventories
                    .Where(inv => skuIds.Contains(inv.SkuId))
                    .ToDictionaryAsync(inv => inv.SkuId, ct);

                foreach (var order in orders)
                {
                    foreach (var item in order.OrderItems)
                    {
                        if (inventories.TryGetValue(item.SkuId, out var inv))
                        {
                            inv.QuantityReserved = Math.Max(0, inv.QuantityReserved - item.Qty);
                            inv.UpdatedAt = now;
                        }
                    }

                    order.Status = (byte)OrderStatus.Cancelled;
                }

                return await db.SaveChangesAsync(ct);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/admin/orders/cleanup-awaiting-payment", async (
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var affected = await mediator.Send(new Command(), ct);
                    return Results.Ok(ApiResponse.Success(new { expiredOrders = affected }));
                })
                .WithName("CleanupAwaitingPayment")
                .WithTags("Admin Orders")
                .RequireAuthorization(Permissions.Orders.Edit);
            }
        }
    }
}
