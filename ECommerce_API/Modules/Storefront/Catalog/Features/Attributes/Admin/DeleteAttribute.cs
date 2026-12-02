using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Features.Attributes
{
    public static class DeleteAttribute
    {
        public sealed record Command(int AttributeId) : IRequest;

        internal sealed class Handler(IApplicationDbContext db)
            : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                var e = await db.AttributeDefinitions.FirstOrDefaultAsync(x => x.AttributeId == c.AttributeId && !x.IsDeleted, ct);
                if (e is null) return;

                // Chặn xoá nếu đang được dùng ở ProductAttributeValues
                var inUse = await db.ProductAttributeValues.AnyAsync(x => x.AttributeId == c.AttributeId, ct);
                if (inUse) throw new InvalidOperationException("Cannot delete attribute: it's in use by products.");

                e.IsDeleted = true;
                await db.SaveChangesAsync(ct);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapDelete("api/v1/attributes/{id:int}", async (int id, ISender mediator, CancellationToken ct) =>
                {
                    await mediator.Send(new Command(id), ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                })
                .WithName("DeleteAttribute")
                .WithTags("Attributes")
                .RequireAuthorization(Permissions.Products.Delete);
            }
        }
    }
}
