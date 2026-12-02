using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
using ECommerce_Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Features.Categories
{
    public static class DeleteCategory
    {
        public sealed record Command(int CategoryId) : IRequest;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                var cat = await db.Categories.FirstOrDefaultAsync(x => x.CategoryId == c.CategoryId && !x.IsDeleted, ct);
                if (cat is null) return;

                var hasChildren = await db.Categories.AnyAsync(x => x.ParentId == c.CategoryId && !x.IsDeleted, ct);
                if (hasChildren) throw new InvalidOperationException("Cannot delete a category that has children.");

                var hasProducts = await db.ProductCategories.AnyAsync(x => x.CategoryId == c.CategoryId, ct);
                if (hasProducts) throw new InvalidOperationException("Cannot delete a category that has products.");

                cat.IsDeleted = true;
                await db.SaveChangesAsync(ct);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapDelete("api/v1/categories/{id:int}", async (
                    int id,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    await mediator.Send(new Command(id), ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                })
                .WithName("DeleteCategory")
                .WithTags("Categories")
                .RequireAuthorization(Permissions.Products.Delete);
            }
        }
    }
}
