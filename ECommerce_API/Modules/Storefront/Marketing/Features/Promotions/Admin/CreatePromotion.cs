using ECommerce_API.Common.Models;
using ECommerce_Application.Common.Interfaces;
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
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;

namespace ECommerce_API.Modules.Marketing.Features.Promotions
{
    public static class CreatePromotion
    {
        public sealed record Request(
            string? Code,
            string Name,
            byte Type,
            int Value,
            DateTime? StartsAt,
            DateTime? EndsAt,
            bool IsActive,
            byte Scope,
            long? MinOrderAmount,
            long? MaxDiscountAmount,
            int? MaxRedemptions,
            IEnumerable<int>? CategoryIds,
            IEnumerable<long>? ProductIds
        );

        public sealed record Command(
            string? Code,
            string Name,
            byte Type,
            int Value,
            DateTime? StartsAt,
            DateTime? EndsAt,
            bool IsActive,
            byte Scope,
            long? MinOrderAmount,
            long? MaxDiscountAmount,
            int? MaxRedemptions,
            IEnumerable<int>? CategoryIds,
            IEnumerable<long>? ProductIds
        ) : IRequest<int>;

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.Name).NotEmpty().MaximumLength(255);
                RuleFor(x => x.Code).MaximumLength(50);
                RuleFor(x => x.Value).GreaterThan(0);
            }
        }

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command, int>
        {
            public async Task<int> Handle(Command c, CancellationToken ct)
            {
                if (!string.IsNullOrEmpty(c.Code))
                {
                    var exists = await db.Promotions.AnyAsync(x => x.Code == c.Code, ct);
                    if (exists) throw new InvalidOperationException("Promotion code already exists.");
                }

                var promotion = new Promotion
                {
                    Code = c.Code,
                    Name = c.Name.Trim(),
                    Type = c.Type,
                    Value = c.Value,
                    StartsAt = c.StartsAt,
                    EndsAt = c.EndsAt,
                    IsActive = c.IsActive,
                    Scope = c.Scope,
                    MinOrderAmount = c.MinOrderAmount,
                    MaxDiscountAmount = c.MaxDiscountAmount,
                    MaxRedemptions = c.MaxRedemptions,
                    RedemptionsCount = 0
                };

                db.Promotions.Add(promotion);
                await db.SaveChangesAsync(ct);

                if (c.CategoryIds != null && c.CategoryIds.Any())
                {
                    foreach (var catId in c.CategoryIds)
                    {
                        db.PromotionCategories.Add(new PromotionCategory { PromotionId = promotion.PromotionId, CategoryId = catId });
                    }
                }

                if (c.ProductIds != null && c.ProductIds.Any())
                {
                    foreach (var prodId in c.ProductIds)
                    {
                        db.PromotionProducts.Add(new PromotionProduct { PromotionId = promotion.PromotionId, ProductId = prodId });
                    }
                }

                if ((c.CategoryIds != null && c.CategoryIds.Any()) || (c.ProductIds != null && c.ProductIds.Any()))
                {
                    await db.SaveChangesAsync(ct);
                }

                return promotion.PromotionId;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/promotions", async (Request req, ISender mediator, CancellationToken ct) =>
                {
                    var command = new Command(
                        req.Code, req.Name, req.Type, req.Value, req.StartsAt, req.EndsAt,
                        req.IsActive, req.Scope, req.MinOrderAmount, req.MaxDiscountAmount,
                        req.MaxRedemptions, req.CategoryIds, req.ProductIds);

                    var id = await mediator.Send(command, ct);
                    
                    return Results.CreatedAtRoute("GetPromotionById", new { id }, ApiResponse.Success(new { promotionId = id }));
                })
                .WithName("CreatePromotion")
                .WithTags("Promotions")
                .RequireAuthorization(Permissions.Promotions.Create); // Temporary using Products.Create
            }
        }
    }
}
