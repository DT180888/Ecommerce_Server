using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.AspNetCore.Identity;
using ECommerce_Domain.Entities;

namespace ECommerce_Infrastructure.Configurations;

public class CartRecoveryLogConfig : IEntityTypeConfiguration<CartRecoveryLog>
{
    public void Configure(EntityTypeBuilder<CartRecoveryLog> b)
    {
        b.ToTable("CartRecoveryLogs", "crm");
        b.HasKey(x => x.Id);

        b.Property(x => x.UserId).HasMaxLength(450).IsRequired();
        b.Property(x => x.Channel).HasMaxLength(20).IsRequired().HasDefaultValue("Email");
        b.Property(x => x.TriggerType).HasMaxLength(30).IsRequired().HasDefaultValue("ManualAdmin");
        b.Property(x => x.CouponCodeAttached).HasMaxLength(50);
        b.Property(x => x.SentAt).HasDefaultValueSql("sysutcdatetime()");

        // Scalar indexes (No cross-schema physical FK to Carts or AspNetUsers)
        b.HasIndex(x => new { x.CartId, x.SentAt });
        b.HasIndex(x => new { x.UserId, x.IsRecovered });
    }
}
