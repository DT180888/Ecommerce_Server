using System;

namespace ECommerce_Domain.Entities;

public partial class TicketMessage
{
    public long Id { get; set; }

    public long TicketId { get; set; }

    public string SenderType { get; set; } = "Customer"; // Customer, Agent, System

    public string SenderId { get; set; } = null!;

    public string SenderName { get; set; } = null!;

    public string Message { get; set; } = null!;

    public string? AttachmentsJson { get; set; } // JSON array of string URLs

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public virtual SupportTicket Ticket { get; set; } = null!;
}

