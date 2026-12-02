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
    public static class UpdatePromotion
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
            int Id,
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
        ) : IRequest;

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.Name).NotEmpty().MaximumLength(255);
                RuleFor(x => x.Code).MaximumLength(50);
                RuleFor(x => x.Value).GreaterThan(0);
            }
        }

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                var promotion = await db.Promotions.FindAsync([c.Id], ct);
                if (promotion == null) throw new InvalidOperationException("Promotion not found.");

                if (!string.IsNullOrEmpty(c.Code) && c.Code != promotion.Code)
                {
                    var exists = await db.Promotions.AnyAsync(x => x.Code == c.Code, ct);
                    if (exists) throw new InvalidOperationException("Promotion code already exists.");
                }

                promotion.Code = c.Code;
                promotion.Name = c.Name.Trim();
                promotion.Type = c.Type;
                promotion.Value = c.Value;
                promotion.StartsAt = c.StartsAt;
                promotion.EndsAt = c.EndsAt;
                promotion.IsActive = c.IsActive;
                promotion.Scope = c.Scope;
                promotion.MinOrderAmount = c.MinOrderAmount;
                promotion.MaxDiscountAmount = c.MaxDiscountAmount;
                promotion.MaxRedemptions = c.MaxRedemptions;

                // Update relationships only when provided (preserve existing when omitted/null)
                if (c.CategoryIds is not null)
                {
                    var existingCategories = await db.PromotionCategories.Where(x => x.PromotionId == c.Id).ToListAsync(ct);
                    db.PromotionCategories.RemoveRange(existingCategories);

                    foreach (var catId in c.CategoryIds.Distinct())
                    {
                        db.PromotionCategories.Add(new PromotionCategory { PromotionId = c.Id, CategoryId = catId });
                    }
                }

                if (c.ProductIds is not null)
                {
                    var existingProducts = await db.PromotionProducts.Where(x => x.PromotionId == c.Id).ToListAsync(ct);
                    db.PromotionProducts.RemoveRange(existingProducts);

                    foreach (var prodId in c.ProductIds.Distinct())
                    {
                        db.PromotionProducts.Add(new PromotionProduct { PromotionId = c.Id, ProductId = prodId });
                    }
                }

                await db.SaveChangesAsync(ct);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPut("api/v1/promotions/{id}", async (int id, Request req, ISender mediator, CancellationToken ct) =>
                {
                    var command = new Command(
                        id, req.Code, req.Name, req.Type, req.Value, req.StartsAt, req.EndsAt,
                        req.IsActive, req.Scope, req.MinOrderAmount, req.MaxDiscountAmount,
                        req.MaxRedemptions, req.CategoryIds, req.ProductIds);

                    await mediator.Send(command, ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                })
                .WithName("UpdatePromotion")
                .WithTags("Promotions")
                .RequireAuthorization(Permissions.Promotions.Edit);
            }
        }
    }
}
