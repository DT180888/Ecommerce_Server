using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Models;
using ECommerce_Application.Common.Interfaces;
using ECommerce_Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using System.Threading;
using System.Threading.Tasks;
using ECommerce_API.Common.Security;

namespace ECommerce_API.Modules.Catalog.Features.HeroSlides
{
    public static class CreateHeroSlide
    {
        public sealed record Command(
            string BrandText,
            string TitleText,
            string? TagText,
            string? PriceText,
            string ActionUrl,
            int SortOrder,
            HeroSlideAssets Assets
        ) : IRequest<int>;

        internal sealed class Handler(IApplicationDbContext db, IImageStorage storage) : IRequestHandler<Command, int>
        {
            public async Task<int> Handle(Command request, CancellationToken ct)
            {
                var heroSlide = new HeroSlide
                {
                    BrandText = request.BrandText,
                    TitleText = request.TitleText,
                    TagText = request.TagText,
                    PriceText = request.PriceText,
                    ActionUrl = request.ActionUrl,
                    SortOrder = request.SortOrder,
                    IsActive = true,
                    Assets = request.Assets ?? new HeroSlideAssets(),
                    CreatedAt = System.DateTime.UtcNow
                };

                db.HeroSlides.Add(heroSlide);
                await db.SaveChangesAsync(ct);

                var permanentFolder = $"banners/{heroSlide.Id}";
                var assetDetails = new[]
                {
                    heroSlide.Assets.FullscreenDesktop,
                    heroSlide.Assets.FullscreenMobile,
                    heroSlide.Assets.BannerDesktop,
                    heroSlide.Assets.BannerMobile
                };

                var anyMoved = false;
                foreach (var asset in assetDetails)
                {
                    if (asset != null && !string.IsNullOrWhiteSpace(asset.Url))
                    {
                        var relativePath = storage.ExtractRelativePath(asset.Url);
                        if (relativePath.StartsWith("tmp/", System.StringComparison.OrdinalIgnoreCase))
                        {
                            try
                            {
                                var moveResult = await storage.MoveAsync(relativePath, permanentFolder, ct);
                                asset.Url = moveResult.Url;
                                anyMoved = true;
                            }
                            catch
                            {
                                // Nuốt lỗi nếu không di chuyển được file tạm
                            }
                        }
                    }
                }

                if (anyMoved)
                {
                    await db.SaveChangesAsync(ct);
                }

                return heroSlide.Id;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/hero-slides", async (Command req, ISender mediator, CancellationToken ct) =>
                {
                    var id = await mediator.Send(req, ct);
                    return Results.Ok(ApiResponse.Success(new { id }));
                })
                .WithName("CreateHeroSlide")
                .WithTags("HeroSlides")
                .RequireAuthorization(Permissions.Products.Create);
            }
        }
    }
}
