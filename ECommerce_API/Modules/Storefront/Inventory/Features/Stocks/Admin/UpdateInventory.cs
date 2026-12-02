using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Inventory.Features
{
    public static class UpdateInventory
    {
        public sealed record Request(int QuantityOnHand, int QuantityReserved, int ReorderPoint);

        public sealed record Command(
            long SkuId,
            int QuantityOnHand,
            int QuantityReserved,
            int ReorderPoint
        ) : IRequest;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                var inventory = await db.Inventories
                    .FirstOrDefaultAsync(i => i.SkuId == c.SkuId, ct);

                if (inventory is null)
                    throw new KeyNotFoundException($"Inventory for SKU {c.SkuId} not found.");

                inventory.QuantityOnHand = c.QuantityOnHand;
                inventory.QuantityReserved = c.QuantityReserved;
                inventory.ReorderPoint = c.ReorderPoint;
                inventory.UpdatedAt = DateTime.UtcNow;

                await db.SaveChangesAsync(ct);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPatch("api/v1/admin/inventory/{skuId:long}", async (
                    long skuId,
                    Request req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    await mediator.Send(new Command(skuId, req.QuantityOnHand, req.QuantityReserved, req.ReorderPoint), ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                })
                .WithName("UpdateInventory")
                .WithTags("Inventory")
                .RequireAuthorization(Permissions.Products.Edit);
            }
        }
    }
}
