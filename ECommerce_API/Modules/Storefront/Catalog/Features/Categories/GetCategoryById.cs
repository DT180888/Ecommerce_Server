using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_Application.Common.Interfaces;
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
    public static class GetCategoryById
    {
        public sealed record Query(int CategoryId) : IRequest<CategoryDto?>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, CategoryDto?>
        {
            public async Task<CategoryDto?> Handle(Query q, CancellationToken ct)
            {
                return await db.Categories
                    .Where(c => c.CategoryId == q.CategoryId && !c.IsDeleted)
                    .Select(c => new CategoryDto(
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

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/categories/{id:int}", async (
                    int id,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var dto = await mediator.Send(new Query(id), ct);
                    if (dto is null) return Results.NotFound(ApiResponse.Fail("Không tìm thấy dữ liệu"));

                    var res = new Response(
                        dto.CategoryId, dto.Name, dto.Slug, dto.ParentId, dto.CreatedAt,
                        dto.IsFeatured, dto.ImageUrl, dto.ProductCount, dto.ChildCount);

                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("GetCategoryById")
                .WithTags("Categories")
                .AllowAnonymous();
            }
        }
    }
}
