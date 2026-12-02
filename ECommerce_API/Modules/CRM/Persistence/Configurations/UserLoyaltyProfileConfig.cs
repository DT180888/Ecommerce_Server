using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.AspNetCore.Identity;
using ECommerce_Domain.Entities;

namespace ECommerce_Infrastructure.Configurations;

public class UserLoyaltyProfileConfig : IEntityTypeConfiguration<UserLoyaltyProfile>
{
    public void Configure(EntityTypeBuilder<UserLoyaltyProfile> b)
    {
        b.ToTable("UserLoyaltyProfiles", "crm");
        b.HasKey(x => x.UserId);

        b.Property(x => x.PointsBalance).HasDefaultValue(0);
        b.Property(x => x.LifetimePointsEarned).HasDefaultValue(0);
        b.Property(x => x.CurrentTier).HasMaxLength(50).IsRequired().HasDefaultValue("Standard");
        b.Property(x => x.AnnualSpendMinor).HasDefaultValue(0);
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("sysutcdatetime()");

        // CRM-internal relation
        b.HasOne(x => x.Customer)
         .WithMany()
         .HasForeignKey(x => x.CustomerId)
         .IsRequired(false)
         .OnDelete(DeleteBehavior.SetNull);

        // Scalar index
        b.HasIndex(x => x.CustomerId);
    }
}

