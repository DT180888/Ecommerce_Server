using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Ordering.Features.Stats
{
    public static class GetLowStockAlerts
    {
        public sealed record LowStockDto(
            long SkuId,
            long ProductId,
            string ProductName,
            string SkuCode,
            int QuantityOnHand,
            int QuantityReserved,
            int ReorderPoint
        );

        public sealed record Query(int Limit = 10) : IRequest<List<LowStockDto>>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, List<LowStockDto>>
        {
            public async Task<List<LowStockDto>> Handle(Query q, CancellationToken ct)
            {
                var limit = q.Limit <= 0 ? 10 : q.Limit;

                var result = await db.Inventories
                    .AsNoTracking()
                    .Include(i => i.Sku)
                        .ThenInclude(s => s.Product)
                    // Only active SKUs and where stock is low
                    .Where(i => i.Sku.IsActive && i.QuantityOnHand <= i.ReorderPoint)
                    .OrderBy(i => i.QuantityOnHand) // Those with lowest stock first
                    .Take(limit)
                    .Select(i => new LowStockDto(
                        i.SkuId,
                        i.Sku.ProductId,
                        i.Sku.Product.Name,
                        i.Sku.SkuCode,
                        i.QuantityOnHand,
                        i.QuantityReserved,
                        i.ReorderPoint
                    ))
                    .ToListAsync(ct);

                return result;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/admin/stats/low-stock-alerts", async (
                    [FromQuery] int? limit,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var res = await mediator.Send(new Query(limit ?? 10), ct);
                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("GetLowStockAlerts")
                .WithTags("Stats")
                .RequireAuthorization(Permissions.Dashboard.View);
            }
        }
    }
}
