using System;

namespace ECommerce_Domain.Entities;

public partial class CustomerActivity
{
    public long Id { get; set; }

    public long CustomerId { get; set; }

    public string? UserId { get; set; }

    /// <summary>
    /// EventType: OrderPlaced, OrderStatusChanged, CartAbandoned, TicketCreated,
    /// NoteAdded, PointsEarned, PointsSpent, TierUpgraded, TagAssigned
    /// </summary>
    public string EventType { get; set; } = null!;

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    /// <summary>
    /// Structured JSON metadata with event context (e.g. orderId, amount, status)
    /// </summary>
    public string? MetadataJson { get; set; }

    public string? PerformedBy { get; set; } // Customer, Staff, System

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public virtual Customer Customer { get; set; } = null!;
}

