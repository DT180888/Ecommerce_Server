using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Models;
using ECommerce_Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Features.Collections
{
    public static class GetCollectionBySlug
    {
        public sealed record Response(
            int Id,
            string Name,
            string Slug,
            string? Description,
            string? CoverImageUrl,
            bool IsActive
        );

        public sealed record Query(string Slug) : IRequest<Response?>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, Response?>
        {
            public async Task<Response?> Handle(Query q, CancellationToken ct)
            {
                var col = await db.Collections
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Slug == q.Slug, ct);

                if (col == null) return null;

                return new Response(
                    col.Id,
                    col.Name,
                    col.Slug,
                    col.Description,
                    col.CoverImageUrl,
                    col.IsActive
                );
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/collections/slug/{slug}", async (string slug, ISender mediator, CancellationToken ct) =>
                {
                    var res = await mediator.Send(new Query(slug), ct);
                    return res is not null ? Results.Ok(ApiResponse.Success(res)) : Results.NotFound(ApiResponse.Fail("Collection not found"));
                })
                .WithName("GetCollectionBySlug")
                .WithTags("Collections")
                .AllowAnonymous();
            }
        }
    }
}
