using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ECommerce_Domain.Entities;

namespace ECommerce_Infrastructure.Configurations
{
    public class CouponRedemptionConfig : IEntityTypeConfiguration<CouponRedemption>
    {
        public void Configure(EntityTypeBuilder<CouponRedemption> b)
        {
            b.ToTable("CouponRedemptions", "ecom");
            b.HasKey(x => new { x.CouponId, x.UserId }); // m?t user redeem 1 coupon t?i da 1 l?n

            b.Property(x => x.DiscountMinor).IsRequired();
            b.Property(x => x.RedeemedAt).HasDefaultValueSql("sysutcdatetime()");

            b.HasOne<Coupon>()
             .WithMany()
             .HasForeignKey(x => x.CouponId)
             .OnDelete(DeleteBehavior.Cascade);

            b.HasOne<IdentityUser>()              // dbo.AspNetUsers
             .WithMany()
             .HasForeignKey(x => x.UserId)
             .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(x => x.UserId);
        }
    }
}
