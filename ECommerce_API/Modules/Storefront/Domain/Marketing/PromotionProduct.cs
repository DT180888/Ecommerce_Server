using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ECommerce_Domain.Entities
{
    public class PromotionProduct
    {
        public int PromotionId { get; set; }
        public long ProductId { get; set; }
    }
}
