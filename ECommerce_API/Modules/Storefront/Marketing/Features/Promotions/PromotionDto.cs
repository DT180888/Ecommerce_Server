using System;
using System.Collections.Generic;

namespace ECommerce_API.Modules.Marketing.Features.Promotions
{
    public record PromotionDto(
        int PromotionId,
        string? Code,
        string Name,
        byte Type,
        int Value,
        DateTime? StartsAt,
        DateTime? EndsAt,
        bool IsActive,
        int? MaxRedemptions,
        int RedemptionsCount,
        IEnumerable<int> CategoryIds,
        IEnumerable<long> ProductIds,
        byte Scope = 0,
        long? MinOrderAmount = null,
        long? MaxDiscountAmount = null
    );
}
