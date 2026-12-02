using System;

namespace ECommerce_Domain.Entities;

public partial class LoyaltyPointLedger
{
    public long Id { get; set; }

    public string UserId { get; set; } = null!;

    public long? OrderId { get; set; }

    public int PointsDelta { get; set; } // Positive (earned) or Negative (spent/deducted)

    public int BalanceAfter { get; set; }

    public string SourceType { get; set; } = "OrderPurchase"; // OrderPurchase, OrderRefundDeduct, BirthdayGift, AdminManualAdjust, ReferralReward, PointRedemption

    public string Description { get; set; } = null!;

    public string? CreatedByAdminId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

