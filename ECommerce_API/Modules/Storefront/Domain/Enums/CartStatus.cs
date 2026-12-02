using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ECommerce_Domain.Enums
{
    public enum CartStatus : byte
    {
        Active = 1,
        CheckedOut = 2,
        Abandoned = 3
    }
}
