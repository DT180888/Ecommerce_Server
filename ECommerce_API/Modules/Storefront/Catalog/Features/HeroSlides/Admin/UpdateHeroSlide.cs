using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Models;
using ECommerce_API.Common.Security;
using ECommerce_Application.Common.Interfaces;
using ECommerce_Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Features.HeroSlides
{
    public static class UpdateHeroSlide
    {
        public sealed record Command(
            int Id,
            string BrandText,
            string TitleText,
            string? TagText,
            string? PriceText,
            string ActionUrl,
            int SortOrder,
            HeroSlideAssets Assets
        ) : IRequest<bool>;

        public sealed record Request(
            string BrandText,
            string TitleText,
            string? TagText,
            string? PriceText,
            string ActionUrl,
            int SortOrder,
            HeroSlideAssets Assets
        );

        internal sealed class Handler(IApplicationDbContext db, IImageStorage storage) : IRequestHandler<Command, bool>
        {
            public async Task<bool> Handle(Command request, CancellationToken ct)
            {
                var heroSlide = await db.HeroSlides.FindAsync(new object[] { request.Id }, ct);
                if (heroSlide == null) return false;

                var oldUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (heroSlide.Assets != null)
                {
                    if (!string.IsNullOrWhiteSpace(heroSlide.Assets.FullscreenDesktop?.Url)) oldUrls.Add(heroSlide.Assets.FullscreenDesktop.Url);
                    if (!string.IsNullOrWhiteSpace(heroSlide.Assets.FullscreenMobile?.Url)) oldUrls.Add(heroSlide.Assets.FullscreenMobile.Url);
                    if (!string.IsNullOrWhiteSpace(heroSlide.Assets.BannerDesktop?.Url)) oldUrls.Add(heroSlide.Assets.BannerDesktop.Url);
                    if (!string.IsNullOrWhiteSpace(heroSlide.Assets.BannerMobile?.Url)) oldUrls.Add(heroSlide.Assets.BannerMobile.Url);
                }

                heroSlide.BrandText = request.BrandText;
                heroSlide.TitleText = request.TitleText;
                heroSlide.TagText = request.TagText;
                heroSlide.PriceText = request.PriceText;
                heroSlide.ActionUrl = request.ActionUrl;
                heroSlide.SortOrder = request.SortOrder;
                heroSlide.Assets = request.Assets ?? new HeroSlideAssets();
                heroSlide.UpdatedAt = DateTime.UtcNow;

                var permanentFolder = $"banners/{heroSlide.Id}";
                var newAssetDetails = new[]
                {
                    heroSlide.Assets.FullscreenDesktop,
                    heroSlide.Assets.FullscreenMobile,
                    heroSlide.Assets.BannerDesktop,
                    heroSlide.Assets.BannerMobile
                };

                foreach (var asset in newAssetDetails)
                {
                    if (asset != null && !string.IsNullOrWhiteSpace(asset.Url))
                    {
                        var relativePath = storage.ExtractRelativePath(asset.Url);
                        if (relativePath.StartsWith("tmp/", StringComparison.OrdinalIgnoreCase))
                        {
                            try
                            {
                                var moveResult = await storage.MoveAsync(relativePath, permanentFolder, ct);
                                asset.Url = moveResult.Url;
                            }
                            catch
                            {
                                // Nuốt lỗi nếu không di chuyển được file tạm
                            }
                        }
                    }
                }

                var currentUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var asset in newAssetDetails)
                {
                    if (asset != null && !string.IsNullOrWhiteSpace(asset.Url))
                    {
                        currentUrls.Add(asset.Url);
                    }
                }

                foreach (var oldUrl in oldUrls)
                {
                    if (!currentUrls.Contains(oldUrl))
                    {
                        try
                        {
                            await storage.DeleteAsync(oldUrl, ct);
                        }
                        catch
                        {
                            // Nuốt lỗi xóa file
                        }
                    }
                }

                await db.SaveChangesAsync(ct);
                return true;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPut("api/v1/hero-slides/{id}", async (int id, Request req, ISender mediator, CancellationToken ct) =>
                {
                    var command = new Command(
                        id,
                        req.BrandText,
                        req.TitleText,
                        req.TagText,
                        req.PriceText,
                        req.ActionUrl,
                        req.SortOrder,
                        req.Assets
                    );
                    var success = await mediator.Send(command, ct);
                    if (!success) return Results.NotFound(ApiResponse.Fail("Hero slide not found."));
                    return Results.Ok(ApiResponse.Success("Updated successfully."));
                })
                .WithName("UpdateHeroSlide")
                .WithTags("HeroSlides")
                .RequireAuthorization(Permissions.Products.Edit);
            }
        }
    }
}
