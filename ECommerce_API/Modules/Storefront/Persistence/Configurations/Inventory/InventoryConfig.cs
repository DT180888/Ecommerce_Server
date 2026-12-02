using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ECommerce_Domain.Entities;

namespace ECommerce_Infrastructure.Configurations
{
    public class InventoryConfig : IEntityTypeConfiguration<Inventory>
    {
        public void Configure(EntityTypeBuilder<Inventory> b)
        {
            b.ToTable("Inventory", "ecom");

            b.HasKey(x => x.SkuId);
            b.Property(x => x.SkuId).ValueGeneratedNever();

            // Cấu hình FK từ Inventory đến ProductSku (One-to-One)
            b.HasOne<ProductSku>(i => i.Sku)
             .WithOne(p => p.Inventory)
             .HasForeignKey<Inventory>(x => x.SkuId)
             .HasPrincipalKey<ProductSku>(p => p.Id) 
             .OnDelete(DeleteBehavior.Cascade);

            b.Property(x => x.QuantityOnHand).HasDefaultValue(0);
            b.Property(x => x.QuantityReserved).HasDefaultValue(0);
            b.Property(x => x.RowVersion).IsRowVersion();
            b.HasQueryFilter(i => i.Sku.IsActive);  
        }
    }
}

