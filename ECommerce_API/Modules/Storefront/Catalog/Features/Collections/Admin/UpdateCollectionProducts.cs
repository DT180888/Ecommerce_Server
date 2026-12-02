using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Models;
using ECommerce_API.Common.Security;
using ECommerce_Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Features.Collections
{
    public static class UpdateCollectionProducts
    {
        public sealed record Command(int CollectionId, List<long> ProductIds) : IRequest<bool>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command, bool>
        {
            public async Task<bool> Handle(Command request, CancellationToken ct)
            {
                var collection = await db.Collections.FindAsync(new object[] { request.CollectionId }, ct);
                if (collection == null) return false;

                // Remove existing
                var existing = await db.ProductCollections
                    .Where(x => x.CollectionId == request.CollectionId)
                    .ToListAsync(ct);
                
                db.ProductCollections.RemoveRange(existing);

                // Add new
                if (request.ProductIds != null && request.ProductIds.Any())
                {
                    var distinctIds = request.ProductIds.Distinct().ToList();
                    
                    // Verify products exist
                    var validProductIds = await db.Products
                        .Where(p => distinctIds.Contains(p.ProductID) && !p.IsDeleted)
                        .Select(p => p.ProductID)
                        .ToListAsync(ct);

                    var toAdd = validProductIds.Select(pid => new ProductCollection
                    {
                        CollectionId = request.CollectionId,
                        ProductId = pid
                    });

                    db.ProductCollections.AddRange(toAdd);
                }

                await db.SaveChangesAsync(ct);
                return true;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPut("api/v1/collections/{id}/products", async (int id, List<long> productIds, ISender mediator, CancellationToken ct) =>
                {
                    var success = await mediator.Send(new Command(id, productIds), ct);
                    if (!success) return Results.NotFound(ApiResponse.Fail("Collection not found."));
                    return Results.Ok(ApiResponse.Success("Products updated successfully."));
                })
                .WithName("UpdateCollectionProducts")
                .WithTags("Collections")
                .RequireAuthorization(Permissions.Products.Edit);
            }
        }
    }
}
