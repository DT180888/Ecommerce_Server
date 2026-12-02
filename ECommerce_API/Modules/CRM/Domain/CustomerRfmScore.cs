using System;

namespace ECommerce_Domain.Entities;

public partial class CustomerRfmScore
{
    public string UserId { get; set; } = null!; // PK, FK to AspNetUsers

    public long? CustomerId { get; set; }

    public DateTime LastOrderDate { get; set; }

    public int RecencyDays { get; set; } // Số ngày kể từ đơn cuối

    public int OrderCount { get; set; } // Số đơn hoàn tất trong 12 tháng

    public long TotalSpendMinor { get; set; } // Tổng tiền hoàn tất trong 12 tháng

    public int RScore { get; set; } // 1 - 5

    public int FScore { get; set; } // 1 - 5

    public int MScore { get; set; } // 1 - 5

    public string SegmentKey { get; set; } = "NewCustomer"; // Champions, Loyal, Potential, AtRisk, Hibernating, Lost, Promising

    public DateTime CalculatedAt { get; set; } = DateTime.UtcNow;

    public virtual Customer? Customer { get; set; }
}

