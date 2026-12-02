using ECommerce_API.Common.Abstractions;
using ECommerce_Application.Common.Interfaces;
using ECommerce_API.Common.Models;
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

namespace ECommerce_API.Modules.Marketing.Features.Coupons
{
    public static class GetMyVouchers
    {
        public sealed record Query : IRequest<List<CouponDto>>;

        internal sealed class Handler(IApplicationDbContext db, IUserContext userContext)
            : IRequestHandler<Query, List<CouponDto>>
        {
            public async Task<List<CouponDto>> Handle(Query request, CancellationToken ct)
            {
                var userId = userContext.UserId;
                if (string.IsNullOrEmpty(userId))
                    throw new UnauthorizedAccessException();

                var coupons = await db.Coupons
                    .Include(c => c.Promotion)
                    .Where(c => c.OwnerId == userId && !c.IsRedeemed && c.Promotion.IsActive)
                    .OrderByDescending(c => c.Promotion.StartsAt)
                    .ToListAsync(ct);

                return coupons.Select(c => new CouponDto(
                    c.CouponId,
                    c.Code,
                    c.PromotionId,
                    c.IsRedeemed,
                    c.RedeemedBy,
                    c.RedeemedAt,
                    c.OwnerId,
                    new PromotionSummaryDto(
                        c.Promotion.PromotionId,
                        c.Promotion.Code,
                        c.Promotion.Name,
                        c.Promotion.Type,
                        c.Promotion.Value,
                        c.Promotion.StartsAt,
                        c.Promotion.EndsAt
                    )
                )).ToList();
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                var handler = async (ISender mediator, CancellationToken ct) =>
                {
                    try
                    {
                        var result = await mediator.Send(new Query(), ct);
                        return Results.Ok(ApiResponse.Success(result));
                    }
                    catch (UnauthorizedAccessException)
                    {
                        return Results.Unauthorized();
                    }
                };

                app.MapGet("api/v1/me/vouchers", handler)
                    .WithName("GetMyVouchers")
                    .WithTags("Me")
                    .RequireAuthorization();

                app.MapGet("api/v1/me/coupons", handler)
                    .WithTags("Me")
                    .RequireAuthorization();

                // Backward compatibility alias
                app.MapGet("api/v1/coupons/my-vouchers", handler)
                    .ExcludeFromDescription()
                    .RequireAuthorization();
            }
        }
    }
}
