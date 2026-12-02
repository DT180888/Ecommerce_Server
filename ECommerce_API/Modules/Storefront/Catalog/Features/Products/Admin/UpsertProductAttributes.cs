using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
using ECommerce_Domain.Entities;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Catalog.Features.Products
{
    public static class UpsertProductAttributes
    {
        public sealed record Request(List<ProductAttributeItem> Attributes);

        public sealed record ProductAttributeItem(int AttributeId, string? ValueText, decimal? ValueNumber, bool? ValueBool);

        public sealed record ProductAttributeUpsert(int AttributeId, string? ValueText, decimal? ValueNumber, bool? ValueBool);

        public sealed record Command(long ProductId, List<ProductAttributeUpsert> Attributes) : IRequest;

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.ProductId).GreaterThan(0);
                RuleForEach(x => x.Attributes).ChildRules(a =>
                {
                    a.RuleFor(v => v.AttributeId).GreaterThan(0);
                    a.RuleFor(v => new { v.ValueText, v.ValueNumber, v.ValueBool })
                     .Must(v => v.ValueText is not null || v.ValueNumber is not null || v.ValueBool is not null)
                     .WithMessage("At least one value field must be provided.");
                });
            }
        }

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                var productExists = await db.Products.AnyAsync(p => p.ProductID == c.ProductId && !p.IsDeleted, ct);
                if (!productExists) throw new KeyNotFoundException("Product not found.");

                var attrs = c.Attributes ?? new();

                if (attrs.Count > 0)
                {
                    var ids = attrs.Select(a => a.AttributeId).Distinct().ToList();
                    var existIds = await db.AttributeDefinitions
                                           .Where(a => ids.Contains(a.AttributeId))
                                           .Select(a => a.AttributeId)
                                           .ToListAsync(ct);
                    if (existIds.Count != ids.Count)
                        throw new InvalidOperationException("Some attributes not found.");
                }

                await db.ProductAttributeValues
                        .Where(x => x.ProductId == c.ProductId)
                        .ExecuteDeleteAsync(ct);

                foreach (var a in attrs)
                {
                    db.ProductAttributeValues.Add(new ProductAttributeValue
                    {
                        ProductId = c.ProductId,
                        AttributeId = a.AttributeId,
                        ValueText = a.ValueText,
                        ValueNumber = a.ValueNumber,
                        ValueBool = a.ValueBool
                    });
                }

                await db.SaveChangesAsync(ct);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPut("api/v1/products/{id:long}/attributes", async (
                    long id,
                    Request req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var items = (req.Attributes ?? new List<ProductAttributeItem>())
                        .Select(a => new ProductAttributeUpsert(a.AttributeId, a.ValueText, a.ValueNumber, a.ValueBool))
                        .ToList();

                    await mediator.Send(new Command(id, items), ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                })
                .WithName("UpsertProductAttributes")
                .WithTags("Products")
                .RequireAuthorization(Permissions.Products.Edit);
            }
        }
    }
}
