using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

using ECommerce_API.Common.Security;

namespace ECommerce_API.Modules.Catalog.Features.Brands
{
    public static class CreateBrand
    {
        public sealed record Request(string Name, string Slug);

        public sealed record Command(string Name, string Slug) : IRequest<int>;

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
                RuleFor(x => x.Slug).NotEmpty().MaximumLength(200);
            }
        }

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command, int>
        {
            public async Task<int> Handle(Command c, CancellationToken ct)
            {
                var exists = await db.Brands.AnyAsync(x => x.Name == c.Name || x.Slug == c.Slug, ct);
                if (exists) throw new InvalidOperationException("Brand name/slug already exists.");

                var brand = new Brand
                {
                    Name = c.Name.Trim(),
                    Slug = c.Slug.Trim(),
                    CreatedAt = DateTime.UtcNow,
                    IsDeleted = false
                };

                db.Brands.Add(brand);
                await db.SaveChangesAsync(ct);
                return brand.BrandId;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/brands", async (Request req, ISender mediator, CancellationToken ct) =>
                {
                    var command = new Command(req.Name, req.Slug);
                    
                    // Validate manually using DI validator or let MediatR pipeline validate
                    var id = await mediator.Send(command, ct);
                    
                    return Results.CreatedAtRoute("GetBrandById", new { id }, ApiResponse.Success(new { brandId = id }));
                })
                .WithName("CreateBrand")
                .WithTags("Brands")
                .RequireAuthorization(Permissions.Products.Create);
            }
        }
    }
}
