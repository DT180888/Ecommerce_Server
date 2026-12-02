using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Models;
using ECommerce_API.Common.Security;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Features.Collections
{
    public static class ToggleCollectionStatus
    {
        public sealed record Command(int Id) : IRequest<bool>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command, bool>
        {
            public async Task<bool> Handle(Command request, CancellationToken ct)
            {
                var collection = await db.Collections.FindAsync(new object[] { request.Id }, ct);
                if (collection == null) return false;

                collection.IsActive = !collection.IsActive;
                collection.UpdatedAt = DateTime.UtcNow;

                await db.SaveChangesAsync(ct);
                return true;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPatch("api/v1/collections/{id}/toggle-status", async (int id, ISender mediator, CancellationToken ct) =>
                {
                    var success = await mediator.Send(new Command(id), ct);
                    if (!success) return Results.NotFound(ApiResponse.Fail("Collection not found."));
                    return Results.Ok(ApiResponse.Success("Status toggled successfully."));
                })
                .WithName("ToggleCollectionStatus")
                .WithTags("Collections")
                .RequireAuthorization(Permissions.Products.Edit);
            }
        }
    }
}
