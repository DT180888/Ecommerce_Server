using ECommerce_API.Common.Models;
using ECommerce_Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
using System;

namespace ECommerce_API.Modules.Marketing.Features.Promotions
{
    public static class GetPromotionById
    {
        public sealed record Query(int Id, bool IncludeInactive = false) : IRequest<PromotionDto?>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, PromotionDto?>
        {
            public async Task<PromotionDto?> Handle(Query q, CancellationToken ct)
            {
                var p = await db.Promotions
                    .AsNoTracking()
                    .Include(x => x.Coupons) // Maybe not needed if we don't want all coupons here
                    .FirstOrDefaultAsync(x => x.PromotionId == q.Id, ct);

                if (p == null) return null;

                if (!q.IncludeInactive)
                {
                    var now = DateTime.UtcNow;
                    if (!p.IsActive || (p.StartsAt.HasValue && p.StartsAt.Value > now) || (p.EndsAt.HasValue && p.EndsAt.Value < now))
                    {
                        return null;
                    }
                }

                var catIds = await db.PromotionCategories.Where(x => x.PromotionId == p.PromotionId).Select(x => x.CategoryId).ToListAsync(ct);
                var prodIds = await db.PromotionProducts.Where(x => x.PromotionId == p.PromotionId).Select(x => x.ProductId).ToListAsync(ct);

                return new PromotionDto(
                    p.PromotionId, p.Code, p.Name, p.Type, p.Value, p.StartsAt, p.EndsAt,
                    p.IsActive, p.MaxRedemptions, p.RedemptionsCount,
                    catIds, prodIds,
                    p.Scope, p.MinOrderAmount, p.MaxDiscountAmount
                );
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/promotions/{id}", async (int id, HttpContext httpContext, ISender mediator, CancellationToken ct) =>
                {
                    var canViewInactive = httpContext.User.Identity?.IsAuthenticated == true &&
                        (httpContext.User.IsInRole("Admin") ||
                         httpContext.User.HasClaim(Permissions.ClaimType, Permissions.Promotions.View));
                    var result = await mediator.Send(new Query(id, IncludeInactive: canViewInactive), ct);
                    return result is not null ? Results.Ok(ApiResponse.Success(result)) : Results.NotFound(ApiResponse.Fail("Không tìm thấy dữ liệu"));
                })
                .WithName("GetPromotionById")
                .WithTags("Promotions");
            }
        }
    }
}
