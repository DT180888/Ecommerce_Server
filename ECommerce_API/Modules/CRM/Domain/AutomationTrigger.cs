using System;

namespace ECommerce_Domain.Entities;

public partial class AutomationTrigger
{
    public int Id { get; set; }

    public string TriggerName { get; set; } = null!;

    public string EventType { get; set; } = "Birthday"; // Birthday, DormantCustomer, TierUpgrade, FirstOrderThankYou

    public string Channel { get; set; } = "Email"; // Email, SMS, Zalo

    public string TemplateContent { get; set; } = null!;

    public string? CouponCodeTemplate { get; set; } // e.g. "HPBD-2026"

    public bool IsEnabled { get; set; } = true;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

