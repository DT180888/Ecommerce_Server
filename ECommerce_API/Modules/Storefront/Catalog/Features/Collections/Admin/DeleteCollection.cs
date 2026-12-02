using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Models;
using ECommerce_API.Common.Security;
using ECommerce_Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Features.Collections
{
    public static class DeleteCollection
    {
        public sealed record Command(int Id) : IRequest<bool>;

        internal sealed class Handler(IApplicationDbContext db, IImageStorage storage) : IRequestHandler<Command, bool>
        {
            public async Task<bool> Handle(Command request, CancellationToken ct)
            {
                var collection = await db.Collections.FindAsync(new object[] { request.Id }, ct);
                if (collection == null) return false;

                var coverImageUrl = collection.CoverImageUrl;

                db.Collections.Remove(collection);
                await db.SaveChangesAsync(ct);

                if (!string.IsNullOrWhiteSpace(coverImageUrl))
                {
                    var isShared = await db.Collections.AnyAsync(x => x.CoverImageUrl == coverImageUrl, ct);
                    if (!isShared)
                    {
                        try
                        {
                            await storage.DeleteAsync(coverImageUrl, ct);
                        }
                        catch
                        {
                            // Nuốt lỗi xóa file nếu có
                        }
                    }
                }

                return true;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapDelete("api/v1/collections/{id}", async (int id, ISender mediator, CancellationToken ct) =>
                {
                    var success = await mediator.Send(new Command(id), ct);
                    if (!success) return Results.NotFound(ApiResponse.Fail("Collection not found."));
                    return Results.Ok(ApiResponse.Success("Deleted successfully."));
                })
                .WithName("DeleteCollection")
                .WithTags("Collections")
                .RequireAuthorization(Permissions.Products.Delete);
            }
        }
    }
}
