using ECommerce_API.Common.Extensions;
using ECommerce_API.Modules.Marketing.Contracts;
using ECommerce_Application.Common.Interfaces;
using ECommerce_Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Marketing.Services;

[RegisterScoped]
public class MarketingModuleService(IApplicationDbContext db) : IMarketingModule
{
    public async Task<CouponValidationDto?> ValidateCouponAsync(string code, string userId, long orderSubtotalMinor, CancellationToken ct = default)
    {
        var coupon = await db.Coupons
            .Include(c => c.Promotion)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Code == code, ct);

        if (coupon == null)
        {
            return new CouponValidationDto(0, code, 0, string.Empty, 0, 0, 0, false, "Mã giảm giá không tồn tại.");
        }

        if (coupon.IsRedeemed)
        {
            return new CouponValidationDto(coupon.CouponId, code, coupon.PromotionId, coupon.Promotion?.Name ?? "", 0, 0, 0, false, "Mã giảm giá đã được sử dụng.");
        }

        if (!string.IsNullOrEmpty(coupon.OwnerId) && coupon.OwnerId != userId)
        {
            return new CouponValidationDto(coupon.CouponId, code, coupon.PromotionId, coupon.Promotion?.Name ?? "", 0, 0, 0, false, "Mã giảm giá này không thuộc về tài khoản của bạn.");
        }

        var promo = coupon.Promotion;
        if (promo == null || !promo.IsActive)
        {
            return new CouponValidationDto(coupon.CouponId, code, coupon.PromotionId, string.Empty, 0, 0, 0, false, "Chương trình khuyến mãi đã kết thúc hoặc không khả dụng.");
        }

        var now = DateTime.UtcNow;
        if ((promo.StartsAt.HasValue && now < promo.StartsAt.Value) || (promo.EndsAt.HasValue && now > promo.EndsAt.Value))
        {
            return new CouponValidationDto(coupon.CouponId, code, promo.PromotionId, promo.Name, 0, 0, 0, false, "Chương trình khuyến mãi ngoài thời gian áp dụng.");
        }

        if (promo.MinOrderAmount.HasValue && orderSubtotalMinor < promo.MinOrderAmount.Value)
        {
            return new CouponValidationDto(coupon.CouponId, code, promo.PromotionId, promo.Name, 0, 0, 0, false, $"Đơn hàng tối thiểu cần đạt {promo.MinOrderAmount.Value:#,##0}đ để áp dụng mã.");
        }

        long calculatedDiscount = 0;
        if (promo.Type == 0) // Percentage
        {
            calculatedDiscount = (long)Math.Round((double)orderSubtotalMinor * promo.Value / 100.0);
            if (promo.MaxDiscountAmount.HasValue && calculatedDiscount > promo.MaxDiscountAmount.Value)
            {
                calculatedDiscount = promo.MaxDiscountAmount.Value;
            }
        }
        else // Fixed amount
        {
            calculatedDiscount = Math.Min((long)promo.Value, orderSubtotalMinor);
        }

        return new CouponValidationDto(
            coupon.CouponId,
            coupon.Code,
            promo.PromotionId,
            promo.Name,
            promo.Type,
            promo.Value,
            calculatedDiscount,
            true,
            null
        );
    }

    public async Task<bool> RedeemCouponAsync(string code, string userId, long discountMinor, CancellationToken ct = default)
    {
        var coupon = await db.Coupons.FirstOrDefaultAsync(x => x.Code == code && !x.IsRedeemed, ct);
        if (coupon == null) return false;

        coupon.IsRedeemed = true;
        coupon.RedeemedBy = userId;
        coupon.RedeemedAt = DateTime.UtcNow;

        var promotion = await db.Promotions.FindAsync([coupon.PromotionId], ct);
        if (promotion != null)
        {
            promotion.RedemptionsCount++;
        }

        db.CouponRedemptions.Add(new CouponRedemption
        {
            CouponId = coupon.CouponId,
            UserId = userId,
            RedeemedAt = DateTime.UtcNow,
            DiscountMinor = discountMinor
        });

        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> HasUserReviewedProductAsync(string userId, long productId, CancellationToken ct = default)
    {
        return await db.ProductReviews.AnyAsync(r => r.UserId == userId && r.ProductId == productId, ct);
    }
}
