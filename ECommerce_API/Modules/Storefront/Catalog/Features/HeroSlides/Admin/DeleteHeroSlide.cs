using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Models;
using ECommerce_API.Common.Security;
using ECommerce_Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Features.HeroSlides
{
    public static class DeleteHeroSlide
    {
        public sealed record Command(int Id) : IRequest<bool>;

        internal sealed class Handler(IApplicationDbContext db, IImageStorage storage) : IRequestHandler<Command, bool>
        {
            public async Task<bool> Handle(Command request, CancellationToken ct)
            {
                var heroSlide = await db.HeroSlides.FindAsync(new object[] { request.Id }, ct);
                if (heroSlide == null) return false;

                var urlsToDelete = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (heroSlide.Assets != null)
                {
                    if (!string.IsNullOrWhiteSpace(heroSlide.Assets.FullscreenDesktop?.Url)) urlsToDelete.Add(heroSlide.Assets.FullscreenDesktop.Url);
                    if (!string.IsNullOrWhiteSpace(heroSlide.Assets.FullscreenMobile?.Url)) urlsToDelete.Add(heroSlide.Assets.FullscreenMobile.Url);
                    if (!string.IsNullOrWhiteSpace(heroSlide.Assets.BannerDesktop?.Url)) urlsToDelete.Add(heroSlide.Assets.BannerDesktop.Url);
                    if (!string.IsNullOrWhiteSpace(heroSlide.Assets.BannerMobile?.Url)) urlsToDelete.Add(heroSlide.Assets.BannerMobile.Url);
                }

                db.HeroSlides.Remove(heroSlide);
                await db.SaveChangesAsync(ct);

                foreach (var url in urlsToDelete)
                {
                    try
                    {
                        await storage.DeleteAsync(url, ct);
                    }
                    catch
                    {
                        // Nuốt lỗi xóa file
                    }
                }

                return true;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapDelete("api/v1/hero-slides/{id}", async (int id, ISender mediator, CancellationToken ct) =>
                {
                    var success = await mediator.Send(new Command(id), ct);
                    if (!success) return Results.NotFound(ApiResponse.Fail("Hero slide not found."));
                    return Results.Ok(ApiResponse.Success("Deleted successfully."));
                })
                .WithName("DeleteHeroSlide")
                .WithTags("HeroSlides")
                .RequireAuthorization(Permissions.Products.Delete);
            }
        }
    }
}
