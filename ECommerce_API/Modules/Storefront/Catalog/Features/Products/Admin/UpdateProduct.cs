using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
using ECommerce_Domain.Entities;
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

namespace ECommerce_API.Modules.Catalog.Features.Products
{
    public static class UpdateProduct
    {
        public sealed record UpdateAttributeReq(int AttributeId, string? ValueText, decimal? ValueNumber, bool? ValueBool);

        public sealed record ProductAttributeUpdate(int AttributeId, string? ValueText, decimal? ValueNumber, bool? ValueBool);

        public sealed record Request(
            string Name,
            string Slug,
            string? Description,
            byte Status,
            int? BrandId,
            List<int>? CategoryIds,
            List<int>? CollectionIds,
            List<UpdateAttributeReq>? Attributes
        );

        public sealed record Command(
            long ProductId,
            string Name,
            string Slug,
            string? Description,
            byte Status,
            int? BrandId,
            List<int>? CategoryIds,
            List<int>? CollectionIds,
            List<ProductAttributeUpdate>? Attributes
        ) : IRequest;

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.ProductId).GreaterThan(0);
                RuleFor(x => x.Name).NotEmpty().MaximumLength(256);
                RuleFor(x => x.Slug).NotEmpty().MaximumLength(256);
                RuleForEach(x => x.Attributes)
                    .ChildRules(a =>
                    {
                        a.RuleFor(v => v.AttributeId).GreaterThan(0);
                        a.RuleFor(v => new { v.ValueText, v.ValueNumber, v.ValueBool })
                         .Must(v => v.ValueText is not null || v.ValueNumber is not null || v.ValueBool is not null)
                         .WithMessage("At least one value field must be provided.");
                    })
                    .When(x => x.Attributes is not null);
            }
        }

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                var p = await db.Products
                    .Include(x => x.ProductCategories)
                    .Include(x => x.ProductCollections)
                    .FirstOrDefaultAsync(x => x.ProductID == c.ProductId && !x.IsDeleted, ct);

                if (p is null)
                    throw new KeyNotFoundException("Product not found.");

                var slugExists = await db.Products.AnyAsync(x => x.Slug == c.Slug && x.ProductID != c.ProductId && !x.IsDeleted, ct);
                if (slugExists)
                    throw new InvalidOperationException("Product slug already exists.");

                if (c.BrandId.HasValue)
                {
                    var brandExists = await db.Brands.AnyAsync(b => b.BrandId == c.BrandId.Value && !b.IsDeleted, ct);
                    if (!brandExists)
                        throw new InvalidOperationException("Brand not found.");
                }

                if (c.CategoryIds is not null && c.CategoryIds.Count > 0)
                {
                    var categoriesCount = await db.Categories
                        .CountAsync(cat => !cat.IsDeleted && c.CategoryIds.Contains(cat.CategoryId), ct);
                    if (categoriesCount != c.CategoryIds.Count)
                        throw new InvalidOperationException("Some categories not found.");
                }

                if (c.CollectionIds is not null && c.CollectionIds.Count > 0)
                {
                    var collectionsCount = await db.Collections
                        .CountAsync(col => c.CollectionIds.Contains(col.Id), ct);
                    if (collectionsCount != c.CollectionIds.Count)
                        throw new InvalidOperationException("Some collections not found.");
                }

                if (db is not DbContext dbContext)
                    throw new InvalidOperationException("Database context is not a DbContext.");

                using var transaction = await dbContext.Database.BeginTransactionAsync(ct);
                try
                {
                    p.Name = c.Name.Trim();
                    p.Slug = c.Slug.Trim();
                    p.Description = c.Description;
                    p.Status = c.Status;
                    p.BrandId = c.BrandId;
                    p.UpdatedAt = DateTime.UtcNow;

                    // Sync Categories (only when explicitly supplied)
                    if (c.CategoryIds is not null)
                    {
                        var existingCatIds = p.ProductCategories.Select(pc => pc.CategoryId).ToList();
                        var targetCatIds = c.CategoryIds;

                        var toRemove = p.ProductCategories.Where(pc => !targetCatIds.Contains(pc.CategoryId)).ToList();
                        var toAdd = targetCatIds.Where(id => !existingCatIds.Contains(id))
                            .Select(id => new ProductCategory { ProductId = p.ProductID, CategoryId = id })
                            .ToList();

                        db.ProductCategories.RemoveRange(toRemove);
                        db.ProductCategories.AddRange(toAdd);
                    }

                    // Sync Collections (only when explicitly supplied)
                    if (c.CollectionIds is not null)
                    {
                        var existingColIds = p.ProductCollections.Select(pc => pc.CollectionId).ToList();
                        var targetColIds = c.CollectionIds;

                        var toRemoveCols = p.ProductCollections.Where(pc => !targetColIds.Contains(pc.CollectionId)).ToList();
                        var toAddCols = targetColIds.Where(id => !existingColIds.Contains(id))
                            .Select(id => new ProductCollection { ProductId = p.ProductID, CollectionId = id })
                            .ToList();

                        db.ProductCollections.RemoveRange(toRemoveCols);
                        db.ProductCollections.AddRange(toAddCols);
                    }

                    // Sync Attributes
                    if (c.Attributes is not null)
                    {
                        var attributeIds = c.Attributes.Select(a => a.AttributeId).Distinct().ToList();
                        if (attributeIds.Count > 0)
                        {
                            var existIds = await db.AttributeDefinitions
                                                   .Where(a => attributeIds.Contains(a.AttributeId) && !a.IsDeleted)
                                                   .Select(a => a.AttributeId)
                                                   .ToListAsync(ct);
                            if (existIds.Count != attributeIds.Count)
                                throw new InvalidOperationException("Some attributes not found or are deleted.");
                        }

                        // Remove existing attributes
                        await db.ProductAttributeValues
                                .Where(x => x.ProductId == c.ProductId)
                                .ExecuteDeleteAsync(ct);

                        // Add updated attributes
                        foreach (var a in c.Attributes)
                        {
                            db.ProductAttributeValues.Add(new ProductAttributeValue
                            {
                                ProductId = c.ProductId,
                                AttributeId = a.AttributeId,
                                ValueText = a.ValueText,
                                ValueNumber = a.ValueNumber,
                                ValueBool = a.ValueBool
                            });
                        }
                    }

                    await db.SaveChangesAsync(ct);
                    await transaction.CommitAsync(ct);
                }
                catch (Exception)
                {
                    await transaction.RollbackAsync(ct);
                    throw;
                }
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPut("api/v1/products/{id:long}", async (
                    long id,
                    Request req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    await mediator.Send(new Command(
                        id,
                        req.Name,
                        req.Slug,
                        req.Description,
                        req.Status,
                        req.BrandId,
                        req.CategoryIds,
                        req.CollectionIds,
                        req.Attributes?.Select(a => new ProductAttributeUpdate(a.AttributeId, a.ValueText, a.ValueNumber, a.ValueBool)).ToList()
                    ), ct);

                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                })
                .WithName("UpdateProduct")
                .WithTags("Products")
                .RequireAuthorization(Permissions.Products.Edit);
            }
        }
    }
}
