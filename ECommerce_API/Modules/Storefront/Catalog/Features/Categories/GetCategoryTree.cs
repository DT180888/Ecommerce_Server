using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_Application.Common.Interfaces;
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

namespace ECommerce_API.Modules.Catalog.Features.Categories
{
    public static class GetCategoryTree
    {
        public sealed record NodeDto(
            int CategoryId,
            string Name,
            string Slug,
            int? ParentId,
            bool IsFeatured,       
            string? ImageUrl,     
            DateTime CreatedAt,   
            int ProductCount,      
            List<NodeDto> Children
        );

        public sealed record Query : IRequest<IReadOnlyList<NodeDto>>;

        internal sealed class Handler(IApplicationDbContext db)
            : IRequestHandler<Query, IReadOnlyList<NodeDto>>
        {
            public async Task<IReadOnlyList<NodeDto>> Handle(Query q, CancellationToken ct)
            {
                var all = await db.Categories
                    .AsNoTracking()
                    .Where(c => !c.IsDeleted)
                    .Select(c => new
                    {
                        c.CategoryId,
                        c.Name,
                        c.Slug,
                        c.ParentId,
                        c.IsFeatured,
                        c.ImageUrl,
                        c.CreatedAt,
                        ProductCount = c.ProductCategories.Count()
                    })
                    .ToListAsync(ct);

                var lookup = all.ToDictionary(
                    x => x.CategoryId,
                    x => new NodeDto(
                        x.CategoryId,
                        x.Name,
                        x.Slug,
                        x.ParentId,
                        x.IsFeatured,
                        x.ImageUrl,
                        x.CreatedAt,
                        x.ProductCount,
                        new List<NodeDto>()
                    )
                );

                List<NodeDto> roots = new();
                foreach (var item in lookup.Values)
                {
                    if (item.ParentId is null || !lookup.TryGetValue(item.ParentId.Value, out var parent))
                    {
                        roots.Add(item);
                    }
                    else
                    {
                        parent.Children.Add(item);
                    }
                }

                return roots;
            }
        }

        public sealed record NodeResponse(
            int CategoryId,
            string Name,
            string Slug,
            int? ParentId,
            bool IsFeatured,
            string? ImageUrl,
            DateTime CreatedAt,
            int ProductCount,
            IEnumerable<NodeResponse> Children
        );

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/categories/tree", async (
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var roots = await mediator.Send(new Query(), ct);

                    IEnumerable<NodeResponse> MapNodes(IEnumerable<NodeDto> nodes) =>
                        nodes.Select(n => new NodeResponse(
                            n.CategoryId,
                            n.Name,
                            n.Slug,
                            n.ParentId,
                            n.IsFeatured,
                            n.ImageUrl,
                            n.CreatedAt,
                            n.ProductCount,
                            MapNodes(n.Children)
                        ));

                    return Results.Ok(ApiResponse.Success(MapNodes(roots)));
                })
                .WithName("GetCategoryTree")
                .WithTags("Categories")
                .AllowAnonymous();
            }
        }
    }
}
