using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Features.Categories
{
    public static class GetFeaturedCategories
    {
        public sealed record Query : IRequest<IReadOnlyList<CategoryItem>>;

        public sealed record CategoryItem(
            int CategoryId,
            string Name,
            string Slug,
            string Img,
            string ProductCountText
        );

        internal sealed class Handler(IApplicationDbContext db)
            : IRequestHandler<Query, IReadOnlyList<CategoryItem>>
        {
            public async Task<IReadOnlyList<CategoryItem>> Handle(Query request, CancellationToken ct)
            {
                var featuredList = await db.Categories
                    .AsNoTracking()
                    .Where(c => c.IsFeatured && c.ImageUrl != null && !c.IsDeleted)
                    .OrderBy(c => c.Name)
                    .Select(c => new CategoryItem(
                        c.CategoryId,
                        c.Name,
                        c.Slug,
                        c.ImageUrl!,
                        $"{c.ProductCategories.Count()} + SP"
                    ))
                    .Take(6)
                    .ToListAsync(ct);

                return featuredList;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/categories/featured", async (
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var response = await mediator.Send(new Query(), ct);
                    return Results.Ok(ApiResponse.Success(response));
                })
                .WithName("GetFeaturedCategories")
                .WithTags("Categories")
                .AllowAnonymous();
            }
        }
    }
}
