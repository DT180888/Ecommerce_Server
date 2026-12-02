using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Models;
using ECommerce_API.Common.Security;
using ECommerce_Application.Common.Interfaces;
using ECommerce_Domain.Entities;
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
    public static class CreateCollection
    {
        public sealed record Command(
            string Name,
            string Slug,
            string? Description,
            string? CoverImageUrl,
            bool IsActive
        ) : IRequest<int>;

        internal sealed class Handler(IApplicationDbContext db, IImageStorage storage) : IRequestHandler<Command, int>
        {
            public async Task<int> Handle(Command request, CancellationToken ct)
            {
                var exists = await db.Collections.AnyAsync(x => x.Slug == request.Slug, ct);
                if (exists)
                    throw new InvalidOperationException("Collection slug already exists.");

                var collection = new Collection
                {
                    Name = request.Name.Trim(),
                    Slug = request.Slug.Trim(),
                    Description = request.Description?.Trim(),
                    CoverImageUrl = request.CoverImageUrl,
                    IsActive = request.IsActive,
                    CreatedAt = DateTime.UtcNow
                };

                db.Collections.Add(collection);
                await db.SaveChangesAsync(ct);

                if (!string.IsNullOrWhiteSpace(request.CoverImageUrl))
                {
                    var permanentFolder = $"collections/{collection.Id}";
                    try
                    {
                        var relativePath = storage.ExtractRelativePath(request.CoverImageUrl);
                        if (relativePath.StartsWith("tmp/", StringComparison.OrdinalIgnoreCase))
                        {
                            var moveResult = await storage.MoveAsync(relativePath, permanentFolder, ct);
                            collection.CoverImageUrl = moveResult.Url;
                            await db.SaveChangesAsync(ct);
                        }
                    }
                    catch
                    {
                        // Nuốt lỗi nếu không di chuyển được file tạm để không làm hỏng transaction chính
                    }
                }

                return collection.Id;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/collections", async (Command req, ISender mediator, CancellationToken ct) =>
                {
                    var id = await mediator.Send(req, ct);
                    return Results.Ok(ApiResponse.Success(new { id }));
                })
                .WithName("CreateCollection")
                .WithTags("Collections")
                .RequireAuthorization(Permissions.Products.Create);
            }
        }
    }
}
