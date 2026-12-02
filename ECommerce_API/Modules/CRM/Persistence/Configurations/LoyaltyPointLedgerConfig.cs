using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.AspNetCore.Identity;
using ECommerce_Domain.Entities;

namespace ECommerce_Infrastructure.Configurations;

public class LoyaltyPointLedgerConfig : IEntityTypeConfiguration<LoyaltyPointLedger>
{
    public void Configure(EntityTypeBuilder<LoyaltyPointLedger> b)
    {
        b.ToTable("LoyaltyPointLedger", "crm");
        b.HasKey(x => x.Id);

        b.Property(x => x.UserId).HasMaxLength(450).IsRequired();
        b.Property(x => x.SourceType).HasMaxLength(50).IsRequired().HasDefaultValue("OrderPurchase");
        b.Property(x => x.Description).HasMaxLength(255).IsRequired();
        b.Property(x => x.CreatedByAdminId).HasMaxLength(450);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");

        // Scalar indexes (No cross-schema physical FK to AspNetUsers or Orders)
        b.HasIndex(x => new { x.UserId, x.CreatedAt });
        b.HasIndex(x => x.OrderId);
    }
}

