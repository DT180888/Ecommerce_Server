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
    public static class GetCategoryBreadcrumb
    {
        public sealed record BreadcrumbItemDto(int CategoryId, string Name, string Slug);

        public sealed record Query(int CategoryId) : IRequest<IReadOnlyList<BreadcrumbItemDto>>;

        internal sealed class Handler(IApplicationDbContext db)
            : IRequestHandler<Query, IReadOnlyList<BreadcrumbItemDto>>
        {
            public async Task<IReadOnlyList<BreadcrumbItemDto>> Handle(Query q, CancellationToken ct)
            {
                var map = await db.Categories
                    .Where(c => !c.IsDeleted)
                    .Select(c => new { c.CategoryId, c.ParentId, c.Name, c.Slug })
                    .ToDictionaryAsync(x => x.CategoryId, x => (x.ParentId, x.Name, x.Slug), ct);

                var list = new List<BreadcrumbItemDto>();
                int? current = q.CategoryId;
                while (current is not null && map.TryGetValue(current.Value, out var node))
                {
                    list.Add(new BreadcrumbItemDto(current.Value, node.Name, node.Slug));
                    current = node.ParentId;
                }
                list.Reverse();
                return list;
            }
        }

        public sealed record BreadcrumbItemResponse(int CategoryId, string Name, string Slug);
        public sealed record Response(IEnumerable<BreadcrumbItemResponse> Items);

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/categories/{id:int}/breadcrumb", async (
                    int id,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var items = await mediator.Send(new Query(id), ct);
                    
                    var res = new Response(items.Select(i => new BreadcrumbItemResponse(i.CategoryId, i.Name, i.Slug)));
                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("GetCategoryBreadcrumb")
                .WithTags("Categories")
                .AllowAnonymous();
            }
        }
    }
}
