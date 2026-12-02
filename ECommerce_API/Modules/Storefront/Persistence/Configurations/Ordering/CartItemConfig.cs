using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ECommerce_Domain.Entities;

namespace ECommerce_Infrastructure.Configurations
{
    public class CartItemConfig : IEntityTypeConfiguration<CartItem>
    {
        public void Configure(EntityTypeBuilder<CartItem> b)
        {
            b.ToTable("CartItems", "ecom");
            b.HasKey(x => x.CartItemId); // PK don theo model hi?n t?i

            b.Property(x => x.Quantity).IsRequired();
            b.Property(x => x.PriceMinorSnapshot).IsRequired();
            b.Property(x => x.AddedAt).HasDefaultValueSql("GETUTCDATE()");
            b.Property(x => x.IsSelected).HasDefaultValue(true);

            b.HasOne(x => x.Cart)
             .WithMany(c => c.CartItems)
             .HasForeignKey(x => x.CartId)
             .OnDelete(DeleteBehavior.Cascade);

            // Tránh duplicate (CartId, SkuId) trong cùng 1 gi?
            b.HasIndex(x => new { x.CartId, x.SkuId }).IsUnique();
        }
    }
}
