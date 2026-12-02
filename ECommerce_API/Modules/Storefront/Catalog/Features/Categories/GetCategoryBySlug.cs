using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Features.Categories
{
    public static class GetCategoryBySlug
    {
        public sealed record Response(
            int CategoryId,
            string Name,
            string Slug,
            int? ParentId,
            System.DateTime CreatedAt,
            bool IsFeatured,
            string? ImageUrl,
            int ProductCount,
            int ChildCount
        );

        public sealed record Query(string Slug) : IRequest<Response?>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, Response?>
        {
            public async Task<Response?> Handle(Query q, CancellationToken ct)
            {
                return await db.Categories
                    .Where(c => c.Slug == q.Slug && !c.IsDeleted)
                    .Select(c => new Response(
                        c.CategoryId,
                        c.Name,
                        c.Slug,
                        c.ParentId,
                        c.CreatedAt,
                        c.IsFeatured,
                        c.ImageUrl,
                        c.ProductCategories.Count(),
                        c.Children.Count
                    ))
                    .FirstOrDefaultAsync(ct);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/categories/slug/{slug}", async (
                    string slug,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var res = await mediator.Send(new Query(slug), ct);
                    if (res is null) return Results.NotFound(ApiResponse.Fail("Không tìm thấy dữ liệu"));

                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("GetCategoryBySlug")
                .WithTags("Categories")
                .AllowAnonymous();
            }
        }
    }
}
