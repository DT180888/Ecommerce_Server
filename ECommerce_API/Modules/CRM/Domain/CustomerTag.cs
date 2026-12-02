using System;
using System.Collections.Generic;

namespace ECommerce_Domain.Entities;

public partial class CustomerTag
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string ColorHex { get; set; } = "#71717A";

    public string? Description { get; set; }

    public virtual ICollection<UserCustomerTag> UserTags { get; set; } = new List<UserCustomerTag>();
}

