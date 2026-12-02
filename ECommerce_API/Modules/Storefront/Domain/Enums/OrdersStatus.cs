using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ECommerce_Domain.Enums
{
    public enum OrderStatus : byte
    {
        Pending = 0,
        AwaitingPayment = 1,
        Paid = 2,
        Processing = 3,
        Shipped = 4,
        Completed = 5,
        Cancelled = 6,
        Refunded = 7,
        Delivered = 8
    }
}
