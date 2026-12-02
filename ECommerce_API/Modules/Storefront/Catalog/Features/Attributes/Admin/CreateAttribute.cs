using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
using ECommerce_Domain.Entities;
using ECommerce_Domain.Enums;
using FluentValidation;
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
    public static class CreateAttribute
    {
        public sealed record Request(
            string Name,
            string Slug,
            byte DataType,
            string? Unit,
            bool IsFilterable,
            bool IsVariant
        );

        public sealed record Command(
            string Name,
            string Slug,
            byte DataType,
            string? Unit,
            bool IsFilterable,
            bool IsVariant
        ) : IRequest<int>;

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
                RuleFor(x => x.Slug).NotEmpty().MaximumLength(200);
                RuleFor(x => x.Unit).MaximumLength(50).When(x => !string.IsNullOrWhiteSpace(x.Unit));
            }
        }

        internal sealed class Handler(IApplicationDbContext db)
            : IRequestHandler<Command, int>
        {
            public async Task<int> Handle(Command c, CancellationToken ct)
            {
                var dup = await db.AttributeDefinitions.AnyAsync(x => x.Name == c.Name || x.Slug == c.Slug, ct);
                if (dup) throw new InvalidOperationException("Attribute name/slug already exists.");

                var now = DateTime.UtcNow;

                var e = new AttributeDefinition
                {
                    Name = c.Name.Trim(),
                    Slug = c.Slug.Trim(),
                    DataType = (AttributeDataType)c.DataType,
                    Unit = string.IsNullOrWhiteSpace(c.Unit) ? null : c.Unit.Trim(),
                    IsFilterable = c.IsFilterable,
                    IsVariant = c.IsVariant,
                    IsDeleted = false,
                    CreatedAt = now
                };

                db.AttributeDefinitions.Add(e);
                await db.SaveChangesAsync(ct);
                return e.AttributeId;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/attributes", async (Request req, ISender mediator, CancellationToken ct) =>
                {
                    var command = new Command(
                        req.Name,
                        req.Slug,
                        req.DataType,
                        req.Unit,
                        req.IsFilterable,
                        req.IsVariant
                    );
                    var id = await mediator.Send(command, ct);
                    return Results.CreatedAtRoute("GetAttributeById", new { id }, ApiResponse.Success(new { attributeId = id }));
                })
                .WithName("CreateAttribute")
                .WithTags("Attributes")
                .RequireAuthorization(Permissions.Products.Create);
            }
        }
    }
}
