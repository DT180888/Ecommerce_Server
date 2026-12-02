using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ECommerce_Domain.Entities
{
    public class ProductSku
    {
        public long Id { get; set; }
        public long ProductId { get; set; }
        public string SkuCode { get; set; } = null!;
        public long PriceMinor { get; set; }
        public bool IsActive { get; set; } = true;
        public virtual Inventory Inventory { get; set; } = null!;
        public virtual Product Product { get; set; } = null!;
        public virtual ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();
    }
}
