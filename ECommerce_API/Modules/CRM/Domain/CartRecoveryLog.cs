using System;

namespace ECommerce_Domain.Entities;

public partial class CartRecoveryLog
{
    public long Id { get; set; }

    public long CartId { get; set; }

    public string UserId { get; set; } = null!;

    public string Channel { get; set; } = "Email"; // Email, SMS, Zalo

    public string TriggerType { get; set; } = "ManualAdmin"; // ManualAdmin, Auto_2h, Auto_24h

    public string? CouponCodeAttached { get; set; }

    public DateTime SentAt { get; set; } = DateTime.UtcNow;

    public bool IsRecovered { get; set; }

    public long? RecoveredOrderId { get; set; }

    public DateTime? RecoveredAt { get; set; }
}

