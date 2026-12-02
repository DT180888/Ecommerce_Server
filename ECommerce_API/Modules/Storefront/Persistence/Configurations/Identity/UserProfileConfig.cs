using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.AspNetCore.Identity;
using ECommerce_Domain.Entities;

namespace ECommerce_Infrastructure.Configurations
{
    public class UserProfileConfig : IEntityTypeConfiguration<UserProfile>
    {
        public void Configure(EntityTypeBuilder<UserProfile> b)
        {
            b.ToTable("UserProfile", "ecom");

            // PK cung là FK 1–1 t?i AspNetUsers
            b.HasKey(x => x.UserId);

            b.Property(x => x.RowVersion).IsRowVersion();
            b.Property(x => x.FullName).HasMaxLength(150);
            b.Property(x => x.Phone).HasMaxLength(30);
            b.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");

            // DateOnly map m?c d?nh sang date (SQL Server h? tr? ki?u date)
            b.Property(x => x.DateOfBirth).HasColumnType("date");

            // 1–1 t?i AspNetUsers (shadow nav)
            b.HasOne<IdentityUser>()
             .WithOne()
             .HasForeignKey<UserProfile>(x => x.UserId)
             .OnDelete(DeleteBehavior.Cascade);

            // Index ph? tr?
            b.HasIndex(x => x.Phone);
        }
    }
}
