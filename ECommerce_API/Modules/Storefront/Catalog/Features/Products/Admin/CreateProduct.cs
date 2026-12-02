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
    public static class CreateProduct
    {
        public sealed record Request(
            string Name,
            string Slug,
            string? Description,
            byte Status,
            int? BrandId,
            List<CreateSkuReq> Skus,
            List<CreateImageReq> Images,
            List<int> CategoryIds,
            List<int>? CollectionIds,
            List<CreateAttributeReq> Attributes
        );

        public sealed record CreateSkuReq(
            string SkuCode,
            long PriceMinor,
            bool IsActive,
            List<SkuOptionItem> Options
        );

        public sealed record SkuOptionItem(int AttributeId, string Value);

        public sealed record CreateImageReq(string Url, bool IsPrimary = false, int SortOrder = 0, string? SkuCode = null);

        public sealed record CreateAttributeReq(int AttributeId, string? ValueText, decimal? ValueNumber, bool? ValueBool);

        public sealed record SkuOptionUpsert(int AttributeId, string Value);

        public sealed record ProductSkuCreate(string SkuCode, long PriceMinor, bool IsActive, List<SkuOptionUpsert> Options);

        public sealed record ProductImageUpsert(string Url, bool IsPrimary, int SortOrder, string? SkuCode = null);

        public sealed record ProductAttributeUpsert(int AttributeId, string? ValueText, decimal? ValueNumber, bool? ValueBool);

        public sealed record Command(
            string Name, string Slug, string? Description, byte Status, int? BrandId,
            List<ProductSkuCreate> Skus,
            List<ProductImageUpsert> Images,
            List<int> CategoryIds,
            List<int>? CollectionIds,
            List<ProductAttributeUpsert> Attributes
        ) : IRequest<long>;

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.Name).NotEmpty().MaximumLength(256);
                RuleFor(x => x.Slug).NotEmpty().MaximumLength(256);
                RuleForEach(x => x.Skus).ChildRules(sku =>
                {
                    sku.RuleFor(s => s.SkuCode).NotEmpty().MaximumLength(64);
                    sku.RuleFor(s => s.PriceMinor).GreaterThanOrEqualTo(0);
                    sku.RuleForEach(s => s.Options).ChildRules(op =>
                    {
                        op.RuleFor(o => o.AttributeId).GreaterThan(0);
                        op.RuleFor(o => o.Value).NotEmpty().MaximumLength(200);
                    });
                    sku.RuleFor(s => s.Options)
                       .Must(opts => opts is null || opts.Select(o => o.AttributeId).Distinct().Count() == opts.Count)
                       .WithMessage("Duplicate option attribute in a SKU.");
                });
            }
        }

        internal sealed class Handler(IApplicationDbContext db, IImageStorage storage)
            : IRequestHandler<Command, long>
        {
            public async Task<long> Handle(Command c, CancellationToken ct)
            {
                var slugExists = await db.Products.AnyAsync(x => x.Slug == c.Slug && !x.IsDeleted, ct);
                if (slugExists) throw new InvalidOperationException("Product slug already exists.");

                if (c.BrandId is not null)
                {
                    var brandOk = await db.Brands.AnyAsync(b => b.BrandId == c.BrandId && !b.IsDeleted, ct);
                    if (!brandOk) throw new InvalidOperationException("Brand not found.");
                }

                if (c.CategoryIds.Count > 0)
                {
                    var valid = await db.Categories
                        .Where(cat => !cat.IsDeleted && c.CategoryIds.Contains(cat.CategoryId))
                        .Select(cat => cat.CategoryId)
                        .ToListAsync(ct);

                    if (valid.Count != c.CategoryIds.Count)
                        throw new InvalidOperationException("Some categories not found.");
                }

                if (c.CollectionIds is not null && c.CollectionIds.Count > 0)
                {
                    var validCols = await db.Collections
                        .Where(col => c.CollectionIds.Contains(col.Id))
                        .Select(col => col.Id)
                        .ToListAsync(ct);

                    if (validCols.Count != c.CollectionIds.Count)
                        throw new InvalidOperationException("Some collections not found.");
                }

                if (c.Attributes.Count > 0)
                {
                    var ids = c.Attributes.Select(a => a.AttributeId).Distinct().ToList();
                    var ok = await db.AttributeDefinitions
                                      .Where(a => ids.Contains(a.AttributeId) && !a.IsDeleted)
                                      .Select(a => a.AttributeId)
                                      .ToListAsync(ct);
                    if (ok.Count != ids.Count)
                        throw new InvalidOperationException("Some attributes not found.");
                }

                var mainPrimaryCount = c.Images.Count(i => i.IsPrimary && string.IsNullOrWhiteSpace(i.SkuCode));
                if (mainPrimaryCount > 1)
                    throw new InvalidOperationException("Only one primary image is allowed for the product.");

                var skusWithMultiplePrimary = c.Images.Where(i => i.IsPrimary && !string.IsNullOrWhiteSpace(i.SkuCode))
                    .GroupBy(i => i.SkuCode)
                    .Where(g => g.Count() > 1);

                if (skusWithMultiplePrimary.Any())
                    throw new InvalidOperationException("Only one primary image is allowed per SKU.");

                var now = DateTime.UtcNow;

                if (db is not DbContext dbContext)
                {
                    throw new InvalidOperationException("Database context is not a DbContext.");
                }

                using var transaction = await dbContext.Database.BeginTransactionAsync(ct);
                try
                {
                    var p = new Product
                    {
                        Name = c.Name.Trim(),
                        Slug = c.Slug.Trim(),
                        Description = c.Description,
                        Status = c.Status,
                        BrandId = c.BrandId,
                        CreatedAt = now,
                        IsDeleted = false
                    };

                    db.Products.Add(p);
                    await db.SaveChangesAsync(ct);

                    var imgs = c.Images
                        .Select((i, idx) => new ProductImageUpsert(
                            i.Url,
                            i.IsPrimary || idx == 0,
                            i.SortOrder > 0 ? i.SortOrder : idx + 1,
                            i.SkuCode
                        ))
                        .OrderBy(x => x.SortOrder)
                        .ToList();

                    var createdSkuIds = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);

                    if (c.Skus is not null && c.Skus.Count > 0)
                    {
                        var dupSkuCodes = c.Skus.GroupBy(s => s.SkuCode.Trim())
                                                .Where(g => g.Count() > 1)
                                                .Select(g => g.Key).ToList();
                        if (dupSkuCodes.Count > 0)
                            throw new InvalidOperationException($"Duplicated SkuCode(s): {string.Join(", ", dupSkuCodes)}");

                        foreach (var s in c.Skus)
                        {
                            var options = s.Options ?? new();
                            if (options.Count > 0)
                            {
                                var attrIds = options.Select(o => o.AttributeId).Distinct().ToList();
                                var validVariantIds = await db.AttributeDefinitions
                                    .Where(a => attrIds.Contains(a.AttributeId) && a.IsVariant && !a.IsDeleted)
                                    .Select(a => a.AttributeId)
                                    .ToListAsync(ct);
                                if (validVariantIds.Count != attrIds.Count)
                                    throw new InvalidOperationException("Some SKU options reference non-variant or deleted attributes.");
                            }

                            var sku = new ProductSku
                            {
                                ProductId = p.ProductID,
                                SkuCode = s.SkuCode.Trim(),
                                PriceMinor = s.PriceMinor,
                                IsActive = s.IsActive
                            };
                            db.ProductSkus.Add(sku);
                            await db.SaveChangesAsync(ct);

                            createdSkuIds[sku.SkuCode] = sku.Id;

                            var inventory = new ECommerce_Domain.Entities.Inventory
                            {
                                SkuId = sku.Id,
                                QuantityOnHand = 0,
                                QuantityReserved = 0,
                                ReorderPoint = 0,
                                UpdatedAt = now
                            };
                            db.Inventories.Add(inventory);

                            foreach (var op in options)
                            {
                                db.SkuOptionValues.Add(new SkuOptionValue
                                {
                                    SkuId = sku.Id,
                                    AttributeId = op.AttributeId,
                                    Value = op.Value.Trim()
                                });
                            }
                        }
                    }

                    foreach (var i in imgs)
                    {
                        var path = storage.ExtractRelativePath(i.Url);
                        ImageStoredResult res;

                        if (path.StartsWith("tmp/", StringComparison.OrdinalIgnoreCase))
                        {
                            res = await storage.MoveAsync(path, $"products/{p.ProductID}", ct);
                        }
                        else
                        {
                            res = new ImageStoredResult(i.Url, path, "", 0);
                        }

                        long? targetSkuId = null;
                        if (!string.IsNullOrWhiteSpace(i.SkuCode) && createdSkuIds.TryGetValue(i.SkuCode.Trim(), out var skuId))
                        {
                            targetSkuId = skuId;
                        }

                        db.ProductImages.Add(new ProductImage
                        {
                            ProductId = p.ProductID,
                            SkuId = targetSkuId,
                            Url = res.Url,
                            IsPrimary = i.IsPrimary,
                            SortOrder = i.SortOrder,
                            CreatedAt = now
                        });
                    }

                    foreach (var catId in c.CategoryIds)
                    {
                        db.ProductCategories.Add(new ProductCategory
                        {
                            ProductId = p.ProductID,
                            CategoryId = catId
                        });
                    }

                    if (c.CollectionIds is not null)
                    {
                        foreach (var colId in c.CollectionIds)
                        {
                            db.ProductCollections.Add(new ProductCollection
                            {
                                ProductId = p.ProductID,
                                CollectionId = colId
                            });
                        }
                    }

                    foreach (var a in c.Attributes)
                    {
                        db.ProductAttributeValues.Add(new ProductAttributeValue
                        {
                            ProductId = p.ProductID,
                            AttributeId = a.AttributeId,
                            ValueText = a.ValueText,
                            ValueNumber = a.ValueNumber,
                            ValueBool = a.ValueBool
                        });
                    }

                    await db.SaveChangesAsync(ct);
                    await transaction.CommitAsync(ct);
                    return p.ProductID;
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
                app.MapPost("api/v1/products", async (
                    Request req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var id = await mediator.Send(new Command(
                        req.Name, req.Slug, req.Description, req.Status, req.BrandId,
                        req.Skus.Select(s => new ProductSkuCreate(
                            s.SkuCode,
                            s.PriceMinor,
                            s.IsActive,
                            (s.Options ?? new()).Select(o => new SkuOptionUpsert(o.AttributeId, o.Value)).ToList()
                        )).ToList(),
                        req.Images.Select(i => new ProductImageUpsert(i.Url, i.IsPrimary, i.SortOrder, i.SkuCode)).ToList(),
                        req.CategoryIds,
                        req.CollectionIds,
                        req.Attributes.Select(a => new ProductAttributeUpsert(a.AttributeId, a.ValueText, a.ValueNumber, a.ValueBool)).ToList()
                    ), ct);

                    return Results.Created($"/api/v1/products/{id}", ApiResponse.Success(new { productId = id }));
                })
                .WithName("CreateProduct")
                .WithTags("Products")
                .RequireAuthorization(Permissions.Products.Create);
            }
        }
    }
}
