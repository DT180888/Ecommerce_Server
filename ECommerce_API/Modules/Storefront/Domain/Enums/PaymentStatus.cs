using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ECommerce_Domain.Enums
{
    public enum PaymentStatus : byte
    {
        Pending = 0,
        Paid = 1,
        Failed = 2,
        Refunded = 3,
        Succeeded = 4,
    }
}
