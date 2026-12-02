using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

using ECommerce_API.Common.Security;

namespace ECommerce_API.Modules.Catalog.Features.Brands
{
    public static class DeleteBrand
    {
        public sealed record Command(int BrandId) : IRequest;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                var brand = await db.Brands.FirstOrDefaultAsync(x => x.BrandId == c.BrandId && !x.IsDeleted, ct);
                if (brand is null) return; // idempotent

                brand.IsDeleted = true;
                await db.SaveChangesAsync(ct);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapDelete("api/v1/brands/{id:int}", async (int id, ISender mediator, CancellationToken ct) =>
                {
                    await mediator.Send(new Command(id), ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                })
                .WithName("DeleteBrand")
                .WithTags("Brands")
                .RequireAuthorization(Permissions.Products.Delete);
            }
        }
    }
}
