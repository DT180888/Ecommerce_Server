using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Marketing.Contracts;

public sealed record CouponValidationDto(
    long CouponId,
    string Code,
    long PromotionId,
    string PromotionName,
    byte DiscountType, // 0: Percentage, 1: FixedAmount
    long DiscountValue,
    long CalculatedDiscountMinor,
    bool IsValid,
    string? ErrorMessage
);

public interface IMarketingModule
{
    Task<CouponValidationDto?> ValidateCouponAsync(string code, string userId, long orderSubtotalMinor, CancellationToken ct = default);
    Task<bool> RedeemCouponAsync(string code, string userId, long discountMinor, CancellationToken ct = default);
    Task<bool> HasUserReviewedProductAsync(string userId, long productId, CancellationToken ct = default);
}
