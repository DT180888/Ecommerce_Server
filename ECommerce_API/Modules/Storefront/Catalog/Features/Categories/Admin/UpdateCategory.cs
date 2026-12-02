using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
using ECommerce_Application.Common.Interfaces;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Features.Categories
{
    public static class UpdateCategory
    {
        public sealed record Request(
            string Name,
            string Slug,
            int? ParentId,
            bool IsFeatured,
            string? ImageUrl
        );

        public sealed record Command(
            int CategoryId,
            string Name,
            string Slug,
            int? ParentId,
            bool IsFeatured,
            string? ImageUrl
        ) : IRequest;

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.CategoryId).GreaterThan(0);
                RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
                RuleFor(x => x.Slug).NotEmpty().MaximumLength(200);
                RuleFor(x => x.ImageUrl).MaximumLength(500);
            }
        }

        internal sealed class Handler(IApplicationDbContext db, IImageStorage storage)
            : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                var cat = await db.Categories.FirstOrDefaultAsync(x => x.CategoryId == c.CategoryId && !x.IsDeleted, ct);
                if (cat is null) throw new KeyNotFoundException("Category not found.");

                var dup = await db.Categories.AnyAsync(x => x.CategoryId != c.CategoryId && (x.Name == c.Name || x.Slug == c.Slug), ct);
                if (dup) throw new InvalidOperationException("Category name/slug already exists.");

                if (c.ParentId == c.CategoryId) throw new InvalidOperationException("Category cannot be its own parent.");
                if (c.ParentId is not null)
                {
                    var parent = await db.Categories.FirstOrDefaultAsync(x => x.CategoryId == c.ParentId && !x.IsDeleted, ct);
                    if (parent is null) throw new InvalidOperationException("Parent category not found.");

                    var map = await db.Categories
                        .Where(x => !x.IsDeleted)
                        .Select(x => new { x.CategoryId, x.ParentId })
                        .ToListAsync(ct);

                    var parentId = c.ParentId;
                    while (parentId is not null)
                    {
                        if (parentId == c.CategoryId)
                            throw new InvalidOperationException("Cyclic parenting is not allowed.");
                        parentId = map.FirstOrDefault(x => x.CategoryId == parentId)?.ParentId;
                    }
                }

                var oldImageUrl = cat.ImageUrl;

                cat.Name = c.Name.Trim();
                cat.Slug = c.Slug.Trim();
                cat.ParentId = c.ParentId;
                cat.IsFeatured = c.IsFeatured;

                if (c.ImageUrl is not null && c.ImageUrl != oldImageUrl)
                {
                    var relativePath = storage.ExtractRelativePath(c.ImageUrl);
                    var permanentFolder = $"categories/{cat.CategoryId}";

                    if (relativePath.StartsWith("tmp/", StringComparison.OrdinalIgnoreCase))
                    {
                        var moveResult = await storage.MoveAsync(relativePath, permanentFolder, ct);
                        cat.ImageUrl = moveResult.Url;
                    }
                    else
                    {
                        cat.ImageUrl = c.ImageUrl;
                    }

                    if (!string.IsNullOrEmpty(oldImageUrl))
                    {
                        var isShared = await db.Categories
                            .AnyAsync(x => x.ImageUrl == oldImageUrl && x.CategoryId != cat.CategoryId && !x.IsDeleted, ct);
                        if (!isShared)
                        {
                            await storage.DeleteAsync(oldImageUrl, ct);
                        }
                    }
                }
                else if (c.ImageUrl is null && oldImageUrl is not null)
                {
                    var isShared = await db.Categories
                        .AnyAsync(x => x.ImageUrl == oldImageUrl && x.CategoryId != cat.CategoryId && !x.IsDeleted, ct);
                    if (!isShared)
                    {
                        await storage.DeleteAsync(oldImageUrl, ct);
                    }
                    cat.ImageUrl = null;
                }

                cat.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync(ct);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPut("api/v1/categories/{id:int}", async (
                    int id,
                    Request req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    await mediator.Send(new Command(
                        id, req.Name, req.Slug, req.ParentId, req.IsFeatured, req.ImageUrl), ct);

                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                })
                .WithName("UpdateCategory")
                .WithTags("Categories")
                .RequireAuthorization(Permissions.Products.Edit);
            }
        }
    }
}
