using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Models;
using ECommerce_API.Common.Security;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Features.HeroSlides
{
    public static class ToggleHeroSlideStatus
    {
        public sealed record Command(int Id) : IRequest<bool>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command, bool>
        {
            public async Task<bool> Handle(Command request, CancellationToken ct)
            {
                var heroSlide = await db.HeroSlides.FindAsync(new object[] { request.Id }, ct);
                if (heroSlide == null) return false;

                heroSlide.IsActive = !heroSlide.IsActive;
                heroSlide.UpdatedAt = System.DateTime.UtcNow;

                await db.SaveChangesAsync(ct);
                return true;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPatch("api/v1/hero-slides/{id}/toggle-status", async (int id, ISender mediator, CancellationToken ct) =>
                {
                    var success = await mediator.Send(new Command(id), ct);
                    if (!success) return Results.NotFound(ApiResponse.Fail("Hero slide not found."));
                    return Results.Ok(ApiResponse.Success("Status toggled successfully."));
                })
                .WithName("ToggleHeroSlideStatus")
                .WithTags("HeroSlides")
                .RequireAuthorization(Permissions.Products.Edit);
            }
        }
    }
}
