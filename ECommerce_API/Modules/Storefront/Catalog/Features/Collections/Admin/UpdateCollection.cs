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
    public static class UpdateCollection
    {
        public sealed record Command(
            int Id,
            string Name,
            string Slug,
            string? Description,
            string? CoverImageUrl,
            bool IsActive
        ) : IRequest<bool>;

        public sealed record Request(
            string Name,
            string Slug,
            string? Description,
            string? CoverImageUrl,
            bool IsActive
        );

        internal sealed class Handler(IApplicationDbContext db, IImageStorage storage) : IRequestHandler<Command, bool>
        {
            public async Task<bool> Handle(Command request, CancellationToken ct)
            {
                var collection = await db.Collections.FindAsync(new object[] { request.Id }, ct);
                if (collection == null) return false;

                var exists = await db.Collections.AnyAsync(x => x.Slug == request.Slug && x.Id != request.Id, ct);
                if (exists)
                    throw new InvalidOperationException("Collection slug already exists.");

                var oldCoverImageUrl = collection.CoverImageUrl;

                collection.Name = request.Name.Trim();
                collection.Slug = request.Slug.Trim();
                collection.Description = request.Description?.Trim();
                collection.IsActive = request.IsActive;
                collection.UpdatedAt = DateTime.UtcNow;

                if (!string.IsNullOrWhiteSpace(request.CoverImageUrl) && request.CoverImageUrl != oldCoverImageUrl)
                {
                    var relativePath = storage.ExtractRelativePath(request.CoverImageUrl);
                    var permanentFolder = $"collections/{collection.Id}";

                    if (relativePath.StartsWith("tmp/", StringComparison.OrdinalIgnoreCase))
                    {
                        try
                        {
                            var moveResult = await storage.MoveAsync(relativePath, permanentFolder, ct);
                            collection.CoverImageUrl = moveResult.Url;
                        }
                        catch
                        {
                            collection.CoverImageUrl = request.CoverImageUrl;
                        }
                    }
                    else
                    {
                        collection.CoverImageUrl = request.CoverImageUrl;
                    }

                    if (!string.IsNullOrEmpty(oldCoverImageUrl) && oldCoverImageUrl != collection.CoverImageUrl)
                    {
                        var isShared = await db.Collections
                            .AnyAsync(x => x.CoverImageUrl == oldCoverImageUrl && x.Id != collection.Id, ct);
                        if (!isShared)
                        {
                            await storage.DeleteAsync(oldCoverImageUrl, ct);
                        }
                    }
                }
                else if (string.IsNullOrWhiteSpace(request.CoverImageUrl) && !string.IsNullOrEmpty(oldCoverImageUrl))
                {
                    var isShared = await db.Collections
                        .AnyAsync(x => x.CoverImageUrl == oldCoverImageUrl && x.Id != collection.Id, ct);
                    if (!isShared)
                    {
                        await storage.DeleteAsync(oldCoverImageUrl, ct);
                    }
                    collection.CoverImageUrl = null;
                }

                await db.SaveChangesAsync(ct);
                return true;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPut("api/v1/collections/{id}", async (int id, Request req, ISender mediator, CancellationToken ct) =>
                {
                    var command = new Command(
                        id,
                        req.Name,
                        req.Slug,
                        req.Description,
                        req.CoverImageUrl,
                        req.IsActive
                    );
                    var success = await mediator.Send(command, ct);
                    if (!success) return Results.NotFound(ApiResponse.Fail("Collection not found."));
                    return Results.Ok(ApiResponse.Success("Updated successfully."));
                })
                .WithName("UpdateCollection")
                .WithTags("Collections")
                .RequireAuthorization(Permissions.Products.Edit);
            }
        }
    }
}
