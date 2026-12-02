using System;

namespace ECommerce_Domain.Entities;

public partial class CustomerNote
{
    public long Id { get; set; }

    public long? CustomerId { get; set; }

    public string? UserId { get; set; }

    public string AuthorAdminId { get; set; } = null!;

    public string AuthorName { get; set; } = null!;

    public string Content { get; set; } = null!;

    public string Category { get; set; } = "General"; // General, Complaint, Preference, VIPNote

    public bool IsPinned { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public virtual Customer? Customer { get; set; }
}

