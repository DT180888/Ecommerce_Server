using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.AspNetCore.Identity;
using ECommerce_Domain.Entities;

namespace ECommerce_Infrastructure.Configurations
{
    public class ProductReviewConfig : IEntityTypeConfiguration<ProductReview>
    {
        public void Configure(EntityTypeBuilder<ProductReview> b)
        {
            b.ToTable("ProductReview", "ecom");
            b.HasKey(x => x.ReviewId);

            b.Property(x => x.Rating).IsRequired();
            b.Property(x => x.Title).HasMaxLength(200);
            b.Property(x => x.IsApproved).HasDefaultValue(false);
            b.Property(x => x.ReplyMessage).HasMaxLength(2000);
            b.Property(x => x.RepliedByAdminId).HasMaxLength(450);
            b.Property(x => x.RepliedByName).HasMaxLength(150);

            // FK toi Product
            b.HasOne<Product>()
             .WithMany()
             .HasForeignKey(x => x.ProductId)
             .OnDelete(DeleteBehavior.Cascade);

            // FK toi AspNetUsers (UserId) - shadow IdentityUser
            b.HasOne<IdentityUser>()
             .WithMany()
             .HasForeignKey(x => x.UserId)
             .OnDelete(DeleteBehavior.Cascade);

            // Toi uu tra cuu
            b.HasIndex(x => new { x.ProductId, x.IsApproved, x.Rating });
        }
    }
}