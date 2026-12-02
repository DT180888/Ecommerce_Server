using System;

namespace ECommerce_Domain.Entities;

public partial class UserLoyaltyProfile
{
    public string UserId { get; set; } = null!; // PK, FK to AspNetUsers

    public long? CustomerId { get; set; }

    public int PointsBalance { get; set; } = 0;

    public int LifetimePointsEarned { get; set; } = 0;

    public string CurrentTier { get; set; } = "Standard"; // Standard, Silver, Gold, Diamond

    public long AnnualSpendMinor { get; set; } = 0;

    public DateTime? TierExpiresAt { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public virtual Customer? Customer { get; set; }
}

