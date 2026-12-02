using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
using ECommerce_Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Features.Categories
{
    public static class ToggleCategoryFeatured
    {
        public sealed record Request(bool IsFeatured);

        public sealed record Command(int CategoryId, bool IsFeatured) : IRequest;

        internal sealed class Handler(IApplicationDbContext db)
            : IRequestHandler<Command>
        {
            public async Task Handle(Command request, CancellationToken ct)
            {
                var category = await db.Categories.FindAsync(new object[] { request.CategoryId }, ct);
                if (category == null)
                {
                    throw new InvalidOperationException($"Category with ID {request.CategoryId} not found.");
                }

                category.IsFeatured = request.IsFeatured;
                category.UpdatedAt = DateTime.UtcNow;

                await db.SaveChangesAsync(ct);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPatch("api/v1/categories/{id:int}/featured", async (
                    int id,
                    Request req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    await mediator.Send(new Command(id, req.IsFeatured), ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                })
                .WithName("ToggleCategoryFeatured")
                .WithTags("Categories")
                .RequireAuthorization(Permissions.Products.Edit);
            }
        }
    }
}
