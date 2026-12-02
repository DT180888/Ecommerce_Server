using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ECommerce_Domain.Entities;

namespace ECommerce_Infrastructure.Configurations
{
    public class OrderItemConfig : IEntityTypeConfiguration<OrderItem>
    {
        public void Configure(EntityTypeBuilder<OrderItem> b)
        {
            b.ToTable("OrderItems", "ecom");
            b.HasKey(x => x.OrderItemId);

            // 1. Quan h? v?i Order (Cha - Con)
            // Xóa Order -> Xóa luôn Item (Cascade) => CHU?N
            b.HasOne(oi => oi.Order)
             .WithMany(o => o.OrderItems)
             .HasForeignKey(oi => oi.OrderId)
             .OnDelete(DeleteBehavior.Cascade);

            // 2. Quan h? v?i ProductSku (Tham chi?u)
            // QUAN TR?NG: Thay d?i t? b.HasOne<ProductSku>() thành b.HasOne(oi => oi.Sku)
            // Lý do: Ð? EF Core bi?t thu?c tính 'Sku' trong code map v?i quan h? này.
            // N?u không s?a, l?nh .Include(oi => oi.Sku) s? b? l?i.
            b.HasOne(oi => oi.Sku)
             .WithMany()
             .HasForeignKey(oi => oi.SkuId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.Restrict); // Không cho xóa SKU n?u dã có don hàng

            // 3. C?u hình các tru?ng b?t bu?c (Data Integrity)
            b.Property(oi => oi.ProductName).IsRequired().HasMaxLength(255);
            b.Property(oi => oi.SkuName).HasMaxLength(100);
            b.Property(oi => oi.UnitPriceMinor).IsRequired();
            b.Property(oi => oi.LineTotalMinor).IsRequired();
            b.Property(oi => oi.Qty).IsRequired();
        }
    }
}
