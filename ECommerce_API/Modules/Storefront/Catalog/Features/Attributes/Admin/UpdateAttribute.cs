using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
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
    public static class UpdateAttribute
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
            int AttributeId,
            string Name,
            string Slug,
            byte DataType,
            string? Unit,
            bool IsFilterable,
            bool IsVariant
        ) : IRequest;

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.AttributeId).GreaterThan(0);
                RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
                RuleFor(x => x.Slug).NotEmpty().MaximumLength(200);
                RuleFor(x => x.Unit).MaximumLength(50).When(x => !string.IsNullOrWhiteSpace(x.Unit));
            }
        }

        internal sealed class Handler(IApplicationDbContext db)
            : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                var e = await db.AttributeDefinitions.FirstOrDefaultAsync(x => x.AttributeId == c.AttributeId && !x.IsDeleted, ct);
                if (e is null) throw new KeyNotFoundException("Attribute not found.");

                var dup = await db.AttributeDefinitions.AnyAsync(x =>
                    x.AttributeId != c.AttributeId && (x.Name == c.Name || x.Slug == c.Slug), ct);
                if (dup) throw new InvalidOperationException("Attribute name/slug already exists.");

                e.Name = c.Name.Trim();
                e.Slug = c.Slug.Trim();
                e.DataType = (AttributeDataType)c.DataType;
                e.Unit = string.IsNullOrWhiteSpace(c.Unit) ? null : c.Unit.Trim();
                e.IsFilterable = c.IsFilterable;
                e.IsVariant = c.IsVariant;

                await db.SaveChangesAsync(ct);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPut("api/v1/attributes/{id:int}", async (int id, Request req, ISender mediator, CancellationToken ct) =>
                {
                    var command = new Command(
                        id,
                        req.Name,
                        req.Slug,
                        req.DataType,
                        req.Unit,
                        req.IsFilterable,
                        req.IsVariant
                    );
                    await mediator.Send(command, ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                })
                .WithName("UpdateAttribute")
                .WithTags("Attributes")
                .RequireAuthorization(Permissions.Products.Edit);
            }
        }
    }
}
