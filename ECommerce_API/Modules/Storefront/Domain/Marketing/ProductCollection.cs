namespace ECommerce_Domain.Entities
{
    public class ProductCollection
    {
        public long ProductId { get; set; }
        public int CollectionId { get; set; }

        public virtual Product Product { get; set; } = null!;
        public virtual Collection Collection { get; set; } = null!;
    }
}
