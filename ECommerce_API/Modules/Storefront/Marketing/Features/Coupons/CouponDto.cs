using System;

namespace ECommerce_API.Modules.Marketing.Features.Coupons
{
    public record CouponDto(
        int CouponId,
        string Code,
        int PromotionId,
        bool IsRedeemed,
        string? RedeemedBy,
        DateTime? RedeemedAt,
        string? OwnerId,
        PromotionSummaryDto? Promotion
    );

    public record PromotionSummaryDto(
        int PromotionId,
        string? Code,
        string Name,
        byte Type,
        int Value,
        DateTime? StartsAt,
        DateTime? EndsAt
    );
}
