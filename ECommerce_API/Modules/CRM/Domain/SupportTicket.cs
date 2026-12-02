using System;
using System.Collections.Generic;

namespace ECommerce_Domain.Entities;

public partial class SupportTicket
{
    public long Id { get; set; }

    public string TicketCode { get; set; } = null!; // e.g. "TK-202611-0001"

    public long? CustomerId { get; set; }

    public string? UserId { get; set; }

    public long? OrderId { get; set; }

    public string? OrderNumber { get; set; }

    public string Subject { get; set; } = null!;

    public string Category { get; set; } = "GeneralInquiry"; // OrderIssue, DefectiveItem, ReturnRefund, GeneralInquiry

    public string Priority { get; set; } = "Normal"; // Low, Normal, High, Urgent

    public string Status { get; set; } = "Open"; // Open, InProgress, WaitingCustomer, Resolved, Closed

    public string? AssignedAdminId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ResolvedAt { get; set; }

    public DateTime? ClosedAt { get; set; }

    public virtual Customer? Customer { get; set; }

    public virtual ICollection<TicketMessage> Messages { get; set; } = new List<TicketMessage>();

    public virtual ICollection<RmaRequest> RmaRequests { get; set; } = new List<RmaRequest>();
}

