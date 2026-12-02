using System;

namespace ECommerce_Domain.Entities;

public partial class UserCustomerTag
{
    public string UserId { get; set; } = null!;

    public int TagId { get; set; }

    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

    public virtual CustomerTag Tag { get; set; } = null!;
}

