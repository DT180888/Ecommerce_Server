namespace ECommerce_Domain.Entities
{
    public class PromotionCollection
    {
        public int PromotionId { get; set; }
        public int CollectionId { get; set; }

        public virtual Promotion Promotion { get; set; } = null!;
        public virtual Collection Collection { get; set; } = null!;
    }
}
