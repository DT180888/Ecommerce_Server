using System;
using System.Collections.Generic;

namespace ECommerce_Domain.Entities;
public partial class CartItem
{
    public long CartItemId { get; set; }

    public long CartId { get; set; }

    public long SkuId { get; set; }

    public int Quantity { get; set; }

    public long PriceMinorSnapshot { get; set; }

    public DateTime AddedAt { get; set; }

    public bool IsSelected { get; set; } = true;

    public virtual Cart Cart { get; set; } = null!;

}
