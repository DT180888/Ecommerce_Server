using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using ECommerce_API.Common.Security;

namespace ECommerce_API.Modules.Catalog.Features.Brands
{
    public static class UpdateBrand
    {
        public sealed record Request(string Name, string Slug);

        public sealed record Command(int BrandId, string Name, string Slug) : IRequest;

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
                RuleFor(x => x.Slug).NotEmpty().MaximumLength(200);
            }
        }

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                var brand = await db.Brands.FirstOrDefaultAsync(x => x.BrandId == c.BrandId && !x.IsDeleted, ct);
                if (brand is null) throw new KeyNotFoundException("Brand not found.");

                var duplicated = await db.Brands.AnyAsync(x =>
                    x.BrandId != c.BrandId && !x.IsDeleted && (x.Name == c.Name || x.Slug == c.Slug), ct);

                if (duplicated) throw new InvalidOperationException("Brand name/slug already exists.");

                brand.Name = c.Name.Trim();
                brand.Slug = c.Slug.Trim();

                await db.SaveChangesAsync(ct);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPut("api/v1/brands/{id:int}", async (int id, Request req, ISender mediator, CancellationToken ct) =>
                {
                    await mediator.Send(new Command(id, req.Name, req.Slug), ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                })
                .WithName("UpdateBrand")
                .WithTags("Brands")
                .RequireAuthorization(Permissions.Products.Edit);
            }
        }
    }
}
