using ECommerce_API.Common.Models;
using ECommerce_Application.Common.Interfaces;
using ECommerce_Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ECommerce_API.Common.Abstractions;

namespace ECommerce_API.Modules.Marketing.Features.Coupons
{
    public static class AssignCouponToUser
    {
        public sealed record Command(int PromotionId) : IRequest<bool>;

        internal sealed class Handler(IApplicationDbContext db, IUserContext userContext) : IRequestHandler<Command, bool>
        {
            public async Task<bool> Handle(Command c, CancellationToken ct)
            {
                var userId = userContext.UserId;
                if (string.IsNullOrEmpty(userId)) throw new UnauthorizedAccessException();

                var promotion = await db.Promotions.FindAsync([c.PromotionId], ct);
                if (promotion == null || !promotion.IsActive) 
                    throw new InvalidOperationException("Promotion is not active or does not exist.");

                var now = DateTime.UtcNow;
                if ((promotion.StartsAt.HasValue && promotion.StartsAt > now) ||
                    (promotion.EndsAt.HasValue && promotion.EndsAt < now))
                {
                    throw new InvalidOperationException("Promotion is expired or not started.");
                }

                // Check if user already has a coupon for this promotion
                var alreadyHas = await db.Coupons.AnyAsync(x => x.PromotionId == c.PromotionId && x.OwnerId == userId, ct);
                if (alreadyHas) throw new InvalidOperationException("Bạn đã lưu mã giảm giá này rồi.");

                // Find an unassigned coupon
                var availableCoupon = await db.Coupons
                    .FirstOrDefaultAsync(x => x.PromotionId == c.PromotionId && x.OwnerId == null && !x.IsRedeemed, ct);

                if (availableCoupon != null)
                {
                    availableCoupon.OwnerId = userId;
                }
                else
                {
                    // Generate a new one if allowed
                    if (promotion.MaxRedemptions.HasValue && promotion.RedemptionsCount >= promotion.MaxRedemptions.Value)
                    {
                        throw new InvalidOperationException("Đã hết số lượng mã giảm giá.");
                    }

                    var random = new Random();
                    const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
                    var code = new string(Enumerable.Repeat(chars, 8).Select(s => s[random.Next(s.Length)]).ToArray());
                    code = $"P{promotion.PromotionId}-{code}";

                    var newCoupon = new Coupon
                    {
                        PromotionId = promotion.PromotionId,
                        Code = code,
                        IsRedeemed = false,
                        OwnerId = userId
                    };
                    db.Coupons.Add(newCoupon);
                }

                await db.SaveChangesAsync(ct);
                return true;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/promotions/{promotionId}/collect", async (int promotionId, ISender mediator, CancellationToken ct) =>
                {
                    try
                    {
                        await mediator.Send(new Command(promotionId), ct);
                        return Results.Ok(ApiResponse.Success(new { message = "Lưu mã thành công!" }));
                    }
                    catch (InvalidOperationException ex)
                    {
                        return Results.BadRequest(ApiResponse.Fail("Lỗi dữ liệu", new { message = ex.Message }));
                    }
                })
                .WithName("CollectCoupon")
                .WithTags("Coupons")
                .RequireAuthorization();
            }
        }
    }
}
