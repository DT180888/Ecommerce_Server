using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ECommerce_Domain.Enums
{
    public enum ShipmentStatus : byte
    {
        Pending = 0,
        Shipped = 1,
        InTransit = 2,
        Delivered = 3,
        Failed = 4
    }
}
