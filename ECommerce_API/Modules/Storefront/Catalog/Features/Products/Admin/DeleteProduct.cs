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

namespace ECommerce_API.Modules.Catalog.Features.Products
{
    public static class DeleteProduct
    {
        public sealed record Command(long ProductId) : IRequest;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                var p = await db.Products.FirstOrDefaultAsync(x => x.ProductID == c.ProductId && !x.IsDeleted, ct);
                if (p is null) return; // idempotent
                p.IsDeleted = true;
                await db.SaveChangesAsync(ct);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapDelete("api/v1/products/{id:long}", async (
                    long id,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    await mediator.Send(new Command(id), ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                })
                .WithName("DeleteProduct")
                .WithTags("Products")
                .RequireAuthorization(Permissions.Products.Delete);
            }
        }
    }
}
