using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
using ECommerce_Application.Common.Interfaces;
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
    public static class UpsertProductImages
    {
        public sealed record ProductImageDto(string Url, bool IsPrimary, int SortOrder, string? SkuCode = null);

        public sealed record Request(List<ProductImageDto> Images);

        public sealed record Command(long ProductId, List<ProductImageDto> Images) : IRequest;

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.ProductId).GreaterThan(0);
                RuleFor(x => x.Images).NotNull();
            }
        }

        internal sealed class Handler(IApplicationDbContext db, IImageStorage storage) : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                var p = await db.Products
                    .Include(x => x.ProductImages)
                    .FirstOrDefaultAsync(x => x.ProductID == c.ProductId && !x.IsDeleted, ct);

                if (p is null)
                    throw new KeyNotFoundException("Product not found.");

                var mainPrimaryCount = c.Images.Count(i => i.IsPrimary && string.IsNullOrWhiteSpace(i.SkuCode));
                if (mainPrimaryCount > 1)
                    throw new InvalidOperationException("Only one primary image is allowed for the product.");

                var skusWithMultiplePrimary = c.Images.Where(i => i.IsPrimary && !string.IsNullOrWhiteSpace(i.SkuCode))
                    .GroupBy(i => i.SkuCode)
                    .Where(g => g.Count() > 1);

                if (skusWithMultiplePrimary.Any())
                    throw new InvalidOperationException("Only one primary image is allowed per SKU.");

                if (db is not DbContext dbContext)
                    throw new InvalidOperationException("Database context is not a DbContext.");

                using var transaction = await dbContext.Database.BeginTransactionAsync(ct);
                try
                {
                    var now = DateTime.UtcNow;
                    var existingImages = p.ProductImages.Where(i => !i.IsDeleted).ToList();

                    // Determine which ones to delete
                    var targetUrls = c.Images.Select(x => x.Url).ToList();
                    var toDelete = existingImages.Where(i => !targetUrls.Contains(i.Url)).ToList();
                    foreach (var img in toDelete)
                    {
                        img.IsDeleted = true;

                        // KỸ THUẬT DEDUPLICATION SAFETY:
                        // Chỉ xóa file vật lý trên đĩa nếu không còn sản phẩm nào khác đang dùng URL này
                        var isShared = await db.ProductImages
                            .AnyAsync(x => x.Url == img.Url && x.ProductId != p.ProductID && !x.IsDeleted, ct);

                        if (!isShared)
                        {
                            try
                            {
                                var relPath = storage.ExtractRelativePath(img.Url);
                                await storage.DeleteAsync(relPath, ct);
                            }
                            catch { }
                        }
                    }

                    // Get existing SKUs for mapping SkuCode to SkuId
                    var existingSkus = await db.ProductSkus
                        .Where(s => s.ProductId == p.ProductID)
                        .ToDictionaryAsync(s => s.SkuCode, s => s.Id, StringComparer.OrdinalIgnoreCase, ct);

                    // Process input list
                    foreach (var imgDto in c.Images)
                    {
                        var existing = existingImages.FirstOrDefault(i => i.Url == imgDto.Url);
                        if (existing != null)
                        {
                            // Update existing
                            existing.IsPrimary = imgDto.IsPrimary;
                            existing.SortOrder = imgDto.SortOrder;
                            existing.SkuId = !string.IsNullOrWhiteSpace(imgDto.SkuCode) && existingSkus.TryGetValue(imgDto.SkuCode.Trim(), out var existingSkuId) ? existingSkuId : null;
                        }
                        else
                        {
                            // It's a new image
                            string finalUrl = imgDto.Url;
                            var relativePath = storage.ExtractRelativePath(imgDto.Url);

                            if (relativePath.StartsWith("tmp/", StringComparison.OrdinalIgnoreCase))
                            {
                                var moveRes = await storage.MoveAsync(relativePath, $"products/{p.ProductID}", ct);
                                finalUrl = moveRes.Url;
                            }

                            long? targetSkuId = null;
                            if (!string.IsNullOrWhiteSpace(imgDto.SkuCode) && existingSkus.TryGetValue(imgDto.SkuCode.Trim(), out var newSkuId))
                            {
                                targetSkuId = newSkuId;
                            }

                            db.ProductImages.Add(new ProductImage
                            {
                                ProductId = p.ProductID,
                                SkuId = targetSkuId,
                                Url = finalUrl,
                                IsPrimary = imgDto.IsPrimary,
                                SortOrder = imgDto.SortOrder,
                                CreatedAt = now,
                                IsDeleted = false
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
                app.MapPut("api/v1/products/{id:long}/images", async (
                    long id,
                    Request req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    await mediator.Send(new Command(id, req.Images), ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                })
                .WithName("UpsertProductImages")
                .WithTags("Products")
                .RequireAuthorization(Permissions.Products.Edit);
            }
        }
    }
}
