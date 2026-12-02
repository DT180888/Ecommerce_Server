using ECommerce_Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerce_Infrastructure.Configurations
{
    public sealed class PromotionCollectionConfig : IEntityTypeConfiguration<PromotionCollection>
    {
        public void Configure(EntityTypeBuilder<PromotionCollection> b)
        {
            b.ToTable("PromotionCollections", "ecom");
            
            b.HasKey(x => new { x.PromotionId, x.CollectionId });

            b.HasOne(x => x.Promotion)
             .WithMany(p => p.PromotionCollections)
             .HasForeignKey(x => x.PromotionId)
             .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(x => x.Collection)
             .WithMany(c => c.PromotionCollections)
             .HasForeignKey(x => x.CollectionId)
             .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
