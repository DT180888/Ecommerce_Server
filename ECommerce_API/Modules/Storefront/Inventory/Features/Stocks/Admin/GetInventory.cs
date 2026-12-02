using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Inventory.Features
{
    public static class GetInventory
    {
        public sealed record Query(long SkuId) : IRequest<Response>;

        public sealed record Response(
            long SkuId,
            int QuantityOnHand,
            int QuantityReserved,
            int ReorderPoint,
            DateTime UpdatedAt
        );

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, Response>
        {
            public async Task<Response> Handle(Query q, CancellationToken ct)
            {
                var inventory = await db.Inventories
                    .AsNoTracking()
                    .FirstOrDefaultAsync(i => i.SkuId == q.SkuId, ct);

                if (inventory is null)
                    throw new KeyNotFoundException($"Inventory for SKU {q.SkuId} not found.");

                return new Response(
                    inventory.SkuId,
                    inventory.QuantityOnHand,
                    inventory.QuantityReserved,
                    inventory.ReorderPoint,
                    inventory.UpdatedAt
                );
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/admin/inventory/{skuId:long}", async (
                    long skuId,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var res = await mediator.Send(new Query(skuId), ct);
                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("GetInventory")
                .WithTags("Inventory")
                .RequireAuthorization(Permissions.Products.View);
            }
        }
    }
}
