using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_Application.Common.Interfaces;
using ECommerce_Domain.Entities;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

using ECommerce_API.Common.Security;

namespace ECommerce_API.Modules.Catalog.Features.Categories
{
    public static class CreateCategory
    {
        public sealed record Request(
            string Name,
            string Slug,
            int? ParentId,
            bool IsFeatured,
            string? ImageUrl
        );

        public sealed record Command(
            string Name,
            string Slug,
            int? ParentId,
            bool IsFeatured,
            string? ImageUrl
        ) : IRequest<int>;

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
                RuleFor(x => x.Slug).NotEmpty().MaximumLength(200);
                RuleFor(x => x.ImageUrl).MaximumLength(500);
            }
        }

        internal sealed class Handler(IApplicationDbContext db, IImageStorage storage)
            : IRequestHandler<Command, int>
        {
            public async Task<int> Handle(Command c, CancellationToken ct)
            {
                var exists = await db.Categories
                    .AnyAsync(x => x.Name == c.Name || x.Slug == c.Slug, ct);
                if (exists)
                    throw new InvalidOperationException("Category name/slug already exists.");

                if (c.ParentId is not null)
                {
                    var parentExists = await db.Categories
                        .AnyAsync(x => x.CategoryId == c.ParentId && !x.IsDeleted, ct);
                    if (!parentExists)
                        throw new InvalidOperationException("Parent category not found.");
                }

                var e = new Category
                {
                    Name = c.Name.Trim(),
                    Slug = c.Slug.Trim(),
                    ParentId = c.ParentId,
                    IsFeatured = c.IsFeatured,
                    ImageUrl = null,
                    IsDeleted = false,
                    CreatedAt = DateTime.UtcNow
                };
                db.Categories.Add(e);
                await db.SaveChangesAsync(ct);

                if (!string.IsNullOrWhiteSpace(c.ImageUrl))
                {
                    var permanentFolder = $"categories/{e.CategoryId}";
                    try
                    {
                        var relativePath = storage.ExtractRelativePath(c.ImageUrl);
                        if (relativePath.StartsWith("tmp/", StringComparison.OrdinalIgnoreCase))
                        {
                            var moveResult = await storage.MoveAsync(relativePath, permanentFolder, ct);
                            e.ImageUrl = moveResult.Url;
                        }
                        else
                        {
                            e.ImageUrl = c.ImageUrl;
                        }
                        await db.SaveChangesAsync(ct);
                    }
                    catch (Exception ex)
                    {
                        throw new InvalidOperationException($"Failed to move category image: {ex.Message}");
                    }
                }

                return e.CategoryId;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/categories", async (
                    Request req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var id = await mediator.Send(new Command(
                        req.Name, req.Slug, req.ParentId, req.IsFeatured, req.ImageUrl), ct);

                    return Results.Created($"api/v1/categories/{id}", ApiResponse.Success(new { categoryId = id }));
                })
                .WithName("CreateCategory")
                .WithTags("Categories")
                .RequireAuthorization(Permissions.Products.Create);
            }
        }
    }
}
