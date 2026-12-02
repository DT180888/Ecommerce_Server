using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ECommerce_Domain.Entities;

namespace ECommerce_Infrastructure.Configurations
{

    public sealed class ProductCategoryConfig : IEntityTypeConfiguration<ProductCategory>
    {
        public void Configure(EntityTypeBuilder<ProductCategory> b)
        {
            b.ToTable("ProductCategory", "ecom"); // dùng dúng tên b?ng hi?n có

            // PK kép
            b.HasKey(x => new { x.ProductId, x.CategoryId });

            // Map tên c?t DB (dang là ProductID/CategoryID)
            b.Property(x => x.ProductId).HasColumnName("ProductID");
            b.Property(x => x.CategoryId).HasColumnName("CategoryID");

            // Indexes (tùy ch?n)
            b.HasIndex(x => x.ProductId);
            b.HasIndex(x => x.CategoryId);

            // FK ? Product
            b.HasOne(x => x.Product)
             .WithMany(p => p.ProductCategories)      // nh? Product có ICollection<ProductCategory>
             .HasForeignKey(x => x.ProductId)
             .OnDelete(DeleteBehavior.Cascade);       // ho?c Restrict theo policy c?a b?n

            // FK ? Category
            b.HasOne(x => x.Category)
             .WithMany(c => c.ProductCategories)      // nh? Category có ICollection<ProductCategory>
             .HasForeignKey(x => x.CategoryId)
             .OnDelete(DeleteBehavior.Cascade);       // ho?c Restrict

            b.HasQueryFilter(pc => !pc.Product.IsDeleted && !pc.Category.IsDeleted);
        }
    }
}
