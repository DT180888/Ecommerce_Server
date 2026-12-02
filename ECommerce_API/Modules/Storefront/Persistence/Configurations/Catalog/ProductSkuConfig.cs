using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ECommerce_Domain.Entities;

namespace ECommerce_Infrastructure.Configurations;

public class ProductSkuConfig : IEntityTypeConfiguration<ProductSku>
{
    public void Configure(EntityTypeBuilder<ProductSku> b)
    {
        b.ToTable("ProductSkus", "ecom");
        b.HasKey(x => x.Id);

        b.Property(x => x.ProductId)
         .HasColumnName("ProductID");

        b.Property(x => x.SkuCode).IsRequired().HasMaxLength(64);
        b.Property(x => x.PriceMinor).IsRequired();
        b.Property(x => x.IsActive).IsRequired();

        b.HasOne(x => x.Product)          
         .WithMany(p => p.ProductSkus)    
         .HasForeignKey(x => x.ProductId)
         .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(s => s.Inventory)
           .WithOne(i => i.Sku)
           .HasForeignKey<Inventory>(i => i.SkuId)
           .HasPrincipalKey<ProductSku>(p => p.Id) 
           .OnDelete(DeleteBehavior.Cascade);

        b.HasQueryFilter(s => s.IsActive);

        b.HasQueryFilter(ps => !ps.Product.IsDeleted);
    }
}
