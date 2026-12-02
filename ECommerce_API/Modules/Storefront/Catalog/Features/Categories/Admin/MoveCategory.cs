using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
using ECommerce_Application.Common.Interfaces;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Features.Categories
{
    public static class MoveCategory
    {
        public sealed record Request(int? NewParentId);

        public sealed record Command(int CategoryId, int? NewParentId) : IRequest;

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.CategoryId).GreaterThan(0);
            }
        }

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                var cat = await db.Categories.FirstOrDefaultAsync(x => x.CategoryId == c.CategoryId && !x.IsDeleted, ct);
                if (cat is null) throw new KeyNotFoundException("Category not found.");

                if (c.NewParentId == c.CategoryId) throw new InvalidOperationException("Category cannot be its own parent.");
                if (c.NewParentId is not null)
                {
                    var parent = await db.Categories.FirstOrDefaultAsync(x => x.CategoryId == c.NewParentId && !x.IsDeleted, ct);
                    if (parent is null) throw new InvalidOperationException("Parent category not found.");

                    var map = await db.Categories
                        .Where(x => !x.IsDeleted)
                        .Select(x => new { x.CategoryId, x.ParentId })
                        .ToListAsync(ct);
                    var p = c.NewParentId;
                    while (p is not null)
                    {
                        if (p == c.CategoryId) throw new InvalidOperationException("Cyclic parenting is not allowed.");
                        p = map.FirstOrDefault(x => x.CategoryId == p)?.ParentId;
                    }
                }

                cat.ParentId = c.NewParentId;
                await db.SaveChangesAsync(ct);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/categories/{id:int}/move", async (
                    int id,
                    Request req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    await mediator.Send(new Command(id, req.NewParentId), ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                })
                .WithName("MoveCategory")
                .WithTags("Categories")
                .RequireAuthorization(Permissions.Products.Edit);
            }
        }
    }
}
