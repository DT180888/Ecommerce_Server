using System;

namespace ECommerce_Domain.Entities;

public partial class RmaRequest
{
    public long Id { get; set; }

    public long TicketId { get; set; }

    public long OrderId { get; set; }

    public long OrderItemId { get; set; }

    public int Quantity { get; set; } = 1;

    public string Reason { get; set; } = null!;

    public string? ProofImagesJson { get; set; } // JSON array of string URLs

    public string ResolutionAction { get; set; } = "Refund"; // Refund, ExchangeNew, StoreCredit

    public string Status { get; set; } = "PendingApproval"; // PendingApproval, ItemReceived, Approved, Refunded, Rejected

    public long RefundAmountMinor { get; set; } = 0;

    public string? ApprovedByAdminId { get; set; }

    public DateTime? ProcessedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public virtual SupportTicket Ticket { get; set; } = null!;
}

