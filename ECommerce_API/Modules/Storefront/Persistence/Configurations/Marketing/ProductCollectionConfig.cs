using ECommerce_Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerce_Infrastructure.Configurations
{
    public sealed class ProductCollectionConfig : IEntityTypeConfiguration<ProductCollection>
    {
        public void Configure(EntityTypeBuilder<ProductCollection> b)
        {
            b.ToTable("ProductCollections", "ecom");
            
            b.HasKey(x => new { x.ProductId, x.CollectionId });

            b.HasOne(x => x.Product)
             .WithMany(p => p.ProductCollections)
             .HasForeignKey(x => x.ProductId)
             .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(x => x.Collection)
             .WithMany(c => c.ProductCollections)
             .HasForeignKey(x => x.CollectionId)
             .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
