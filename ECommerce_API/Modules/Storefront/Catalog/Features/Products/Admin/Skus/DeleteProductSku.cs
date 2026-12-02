using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Features.Products.Skus
{
    public static class DeleteProductSku
    {
        public sealed record Command(long ProductId, long SkuId, bool Soft = true) : IRequest;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                var sku = await db.ProductSkus
                    .FirstOrDefaultAsync(s => s.Id == c.SkuId && s.ProductId == c.ProductId, ct);

                if (sku is null) return;

                if (c.Soft)
                {
                    sku.IsActive = false;
                }
                else
                {
                    db.ProductSkus.Remove(sku);
                }

                await db.SaveChangesAsync(ct);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapDelete("api/v1/products/{productId:long}/skus/{skuId:long}", async (
                    long productId,
                    long skuId,
                    ISender mediator,
                    CancellationToken ct,
                    bool hard = false) =>
                {
                    await mediator.Send(new Command(productId, skuId, Soft: !hard), ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                })
                .WithName("DeleteProductSku")
                .WithTags("ProductSkus")
                .RequireAuthorization(Permissions.Products.Delete);
            }
        }
    }
}
