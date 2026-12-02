using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ECommerce_Domain.Entities;

namespace ECommerce_Infrastructure.Configurations
{
    public class ProductAttributeValueConfig : IEntityTypeConfiguration<ProductAttributeValue>
    {
        public void Configure(EntityTypeBuilder<ProductAttributeValue> b)
        {
            b.ToTable("ProductAttributeValues", "ecom"); // ho?c "ProductAttributeValue" dúng theo DB b?n

            // PK kép
            b.HasKey(x => new { x.ProductId, x.AttributeId });

            // Map tên c?t DB hi?n có
            b.Property(x => x.ProductId).HasColumnName("ProductID");     // ? quan tr?ng
            b.Property(x => x.AttributeId).HasColumnName("AttributeID"); // n?u DB dùng AttributeID

            // Precision
            b.Property(x => x.ValueNumber).HasPrecision(18, 2);

            // FK -> Product
            b.HasOne(x => x.Product)
             .WithMany(p => p.ProductAttributeValues)
             .HasForeignKey(x => x.ProductId)
             .OnDelete(DeleteBehavior.Cascade);

            // FK -> AttributeDefinition
            b.HasOne(x => x.Attribute)
             .WithMany(a => a.ProductAttributeValues)
             .HasForeignKey(x => x.AttributeId)
             .OnDelete(DeleteBehavior.Restrict);

            // Matching filter v?i AttributeDefinition.IsDeleted (n?u principal có soft delete)
            b.HasQueryFilter(x => !x.Attribute.IsDeleted);

            // (tu? ch?n) index
            b.HasIndex(x => x.AttributeId);
        }
    }
}
