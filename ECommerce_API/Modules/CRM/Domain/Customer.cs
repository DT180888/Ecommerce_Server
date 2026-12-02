using System;
using System.Collections.Generic;

namespace ECommerce_Domain.Entities;

public partial class Customer
{
    public long CustomerId { get; set; }

    /// <summary>
    /// Nullable link to AspNetUsers.
    /// If customer purchased at POS or as a Guest, UserId is null.
    /// If customer later creates/links a web account, UserId is populated.
    /// </summary>
    public string? UserId { get; set; }

    public string FullName { get; set; } = null!;

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string CustomerType { get; set; } = "Individual"; // Individual, Corporate, Guest

    public string Source { get; set; } = "Storefront"; // Web, Storefront, POS_Counter, Zalo, Facebook

    public string? Gender { get; set; } // Male, Female, Other

    public DateOnly? DateOfBirth { get; set; }

    public long TotalSpendMinor { get; set; } = 0;

    public int TotalOrdersCount { get; set; } = 0;

    public DateTime FirstSeenAt { get; set; } = DateTime.UtcNow;

    public DateTime LastSeenAt { get; set; } = DateTime.UtcNow;

    public bool IsDeleted { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    // Navigations
    public virtual ICollection<CustomerActivity> Activities { get; set; } = new List<CustomerActivity>();
    public virtual ICollection<CustomerNote> Notes { get; set; } = new List<CustomerNote>();
    public virtual ICollection<SupportTicket> SupportTickets { get; set; } = new List<SupportTicket>();
}

