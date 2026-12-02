using ECommerce_Application.Common.Interfaces;
using ECommerce_Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Marketing.Features.Coupons
{
    public static class RedeemCoupon
    {
        public sealed record Command(string Code, string UserId, long DiscountMinor) : IRequest<bool>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command, bool>
        {
            public async Task<bool> Handle(Command c, CancellationToken ct)
            {
                var coupon = await db.Coupons.FirstOrDefaultAsync(x => x.Code == c.Code && !x.IsRedeemed, ct);
                if (coupon == null) return false;

                coupon.IsRedeemed = true;
                coupon.RedeemedBy = c.UserId;
                coupon.RedeemedAt = DateTime.UtcNow;

                var promotion = await db.Promotions.FindAsync([coupon.PromotionId], ct);
                if (promotion != null)
                {
                    promotion.RedemptionsCount++;
                }

                db.CouponRedemptions.Add(new CouponRedemption
                {
                    CouponId = coupon.CouponId,
                    UserId = c.UserId,
                    RedeemedAt = DateTime.UtcNow,
                    DiscountMinor = c.DiscountMinor
                });

                await db.SaveChangesAsync(ct);
                return true;
            }
        }
    }
}
