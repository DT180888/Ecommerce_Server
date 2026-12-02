using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Features.Brands
{
    public static class GetBrandBySlug
    {
        public sealed record Response(int BrandId, string Name, string Slug, DateTime CreatedAt);

        public sealed record Query(string Slug) : IRequest<Response?>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, Response?>
        {
            public async Task<Response?> Handle(Query q, CancellationToken ct)
            {
                return await db.Brands
                    .Where(b => b.Slug == q.Slug && !b.IsDeleted)
                    .Select(b => new Response(b.BrandId, b.Name, b.Slug, b.CreatedAt))
                    .FirstOrDefaultAsync(ct);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/brands/slug/{slug}", async (string slug, ISender mediator, CancellationToken ct) =>
                {
                    var res = await mediator.Send(new Query(slug), ct);
                    return res is null ? Results.NotFound(ApiResponse.Fail("Không tìm thấy dữ liệu")) : Results.Ok(ApiResponse.Success(res));
                })
                .WithName("GetBrandBySlug")
                .WithTags("Brands")
                .AllowAnonymous();
            }
        }
    }
}
