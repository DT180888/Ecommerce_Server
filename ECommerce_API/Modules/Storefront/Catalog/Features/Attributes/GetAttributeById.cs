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

namespace ECommerce_API.Modules.Catalog.Features.Attributes
{
    public static class GetAttributeById
    {
        public sealed record Response(
            int AttributeId,
            string Name,
            string Slug,
            byte DataType,
            string? Unit,
            bool IsFilterable,
            bool IsVariant,
            DateTime CreatedAt
        );

        public sealed record Query(int AttributeId) : IRequest<Response?>;

        internal sealed class Handler(IApplicationDbContext db)
            : IRequestHandler<Query, Response?>
        {
            public async Task<Response?> Handle(Query q, CancellationToken ct)
            {
                return await db.AttributeDefinitions
                    .Where(a => a.AttributeId == q.AttributeId && !a.IsDeleted)
                    .Select(a => new Response(
                        a.AttributeId,
                        a.Name,
                        a.Slug,
                        (byte)a.DataType,
                        a.Unit,
                        a.IsFilterable,
                        a.IsVariant,
                        a.CreatedAt
                    ))
                    .FirstOrDefaultAsync(ct);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/attributes/{id:int}", async (int id, ISender mediator, CancellationToken ct) =>
                {
                    var res = await mediator.Send(new Query(id), ct);
                    return res is null ? Results.NotFound(ApiResponse.Fail("Không tìm thấy dữ liệu")) : Results.Ok(ApiResponse.Success(res));
                })
                .WithName("GetAttributeById")
                .WithTags("Attributes")
                .AllowAnonymous();
            }
        }
    }
}
