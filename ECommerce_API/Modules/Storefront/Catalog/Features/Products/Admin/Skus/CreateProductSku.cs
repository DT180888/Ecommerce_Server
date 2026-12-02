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

namespace ECommerce_API.Modules.Catalog.Features.Products.Skus
{
    public static class CreateProductSku
    {
        public sealed record Request(
            string SkuCode,
            long PriceMinor,
            bool IsActive,
            List<SkuOptionItem> Options
        );

        public sealed record SkuOptionItem(int AttributeId, string Value);

        public sealed record Command(
            long ProductId,
            string SkuCode,
            long PriceMinor,
            bool IsActive,
            IEnumerable<(int AttributeId, string Value)> Options
        ) : IRequest<long>;

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.ProductId).GreaterThan(0);
                RuleFor(x => x.SkuCode).NotEmpty().MaximumLength(64);
                RuleFor(x => x.PriceMinor).GreaterThanOrEqualTo(0);
                RuleForEach(x => x.Options).ChildRules(r =>
                {
                    r.RuleFor(o => o.AttributeId).GreaterThan(0);
                    r.RuleFor(o => o.Value).NotEmpty().MaximumLength(200);
                });
            }
        }

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command, long>
        {
            public async Task<long> Handle(Command c, CancellationToken ct)
            {
                var productOk = await db.Products.AnyAsync(p => p.ProductID == c.ProductId && !p.IsDeleted, ct);
                if (!productOk) throw new InvalidOperationException("Product not found.");

                var dup = await db.ProductSkus.AnyAsync(s => s.ProductId == c.ProductId && s.SkuCode == c.SkuCode, ct);
                if (dup) throw new InvalidOperationException("SkuCode already exists in this product.");

                var optList = (c.Options ?? Enumerable.Empty<(int AttributeId, string Value)>()).ToList();

                if (optList.Select(x => x.AttributeId).Distinct().Count() != optList.Count)
                    throw new InvalidOperationException("Duplicate attribute in options.");

                if (optList.Count > 0)
                {
                    var attrIds = optList.Select(x => x.AttributeId).Distinct().ToList();
                    var valid = await db.AttributeDefinitions
                        .Where(a => attrIds.Contains(a.AttributeId) && a.IsVariant && !a.IsDeleted)
                        .Select(a => a.AttributeId).ToListAsync(ct);
                    if (valid.Count != attrIds.Count)
                        throw new InvalidOperationException("Some options reference non-variant or deleted attributes.");
                }

                var sku = new ProductSku
                {
                    ProductId = c.ProductId,
                    SkuCode = c.SkuCode.Trim(),
                    PriceMinor = c.PriceMinor,
                    IsActive = c.IsActive
                };

                db.ProductSkus.Add(sku);
                await db.SaveChangesAsync(ct);

                var now = DateTime.UtcNow;

                var inventory = new ECommerce_Domain.Entities.Inventory
                {
                    SkuId = sku.Id,
                    QuantityOnHand = 0,
                    QuantityReserved = 0,
                    ReorderPoint = 0,
                    UpdatedAt = now
                };
                db.Inventories.Add(inventory);

                foreach (var (attrId, val) in optList)
                {
                    db.SkuOptionValues.Add(new SkuOptionValue
                    {
                        SkuId = sku.Id,
                        AttributeId = attrId,
                        Value = val.Trim()
                    });
                }

                await db.SaveChangesAsync(ct);
                return sku.Id;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/products/{productId:long}/skus", async (
                    long productId,
                    Request req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var id = await mediator.Send(new Command(
                        productId,
                        req.SkuCode,
                        req.PriceMinor,
                        req.IsActive,
                        (req.Options ?? new()).Select(o => (o.AttributeId, o.Value))
                    ), ct);

                    return Results.Created($"/api/v1/products/{productId}/skus/{id}", ApiResponse.Success(new { skuId = id }));
                })
                .WithName("CreateProductSku")
                .WithTags("ProductSkus")
                .RequireAuthorization(Permissions.Products.Create);
            }
        }
    }
}
