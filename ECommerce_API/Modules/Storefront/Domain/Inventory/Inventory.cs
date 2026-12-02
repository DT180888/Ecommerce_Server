using System;
using System.Collections.Generic;

namespace ECommerce_Domain.Entities;
public partial class Inventory
{
    public long SkuId { get; set; }

    public int QuantityOnHand { get; set; }

    public int QuantityReserved { get; set; }

    public int ReorderPoint { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public DateTime UpdatedAt { get; set; }

    public virtual ProductSku Sku { get; set; } = null!;
}

