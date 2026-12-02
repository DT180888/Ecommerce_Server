using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ECommerce_Domain.Entities;

namespace ECommerce_Infrastructure.Configurations
{
    public class SkuOptionValueConfig : IEntityTypeConfiguration<SkuOptionValue>
    {
        public void Configure(EntityTypeBuilder<SkuOptionValue> b)
        {
            b.ToTable("SkuOptionValues", "ecom");

            // m?i SKU ch? có 1 giá tr? cho 1 attribute
            b.HasKey(x => new { x.SkuId, x.AttributeId });

            b.Property(x => x.Value)
             .IsRequired()
             .HasMaxLength(200);

            // FK -> ProductSkus: xóa SKU thì xóa kèm option values
            b.HasOne<ProductSku>()
             .WithMany()
             .HasForeignKey(x => x.SkuId)
             .OnDelete(DeleteBehavior.Cascade);  

            // FK -> AttributeDefinitions: không cho xóa c?ng n?u dang dùng
            b.HasOne(x => x.Attribute)
             .WithMany(a => a.SkuOptionValues)
             .HasForeignKey(x => x.AttributeId)
             .OnDelete(DeleteBehavior.Restrict);    

            // matching filter d? tránh c?nh báo v?i global filter ? AttributeDefinition
            b.HasQueryFilter(x => !x.Attribute.IsDeleted);

            // Index ph?c v? truy v?n
            b.HasIndex(x => x.SkuId);              
            b.HasIndex(x => x.AttributeId);
        }
    }
}
