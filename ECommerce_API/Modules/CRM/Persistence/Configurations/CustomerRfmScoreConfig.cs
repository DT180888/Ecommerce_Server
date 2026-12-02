using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.AspNetCore.Identity;
using ECommerce_Domain.Entities;

namespace ECommerce_Infrastructure.Configurations;

public class CustomerRfmScoreConfig : IEntityTypeConfiguration<CustomerRfmScore>
{
    public void Configure(EntityTypeBuilder<CustomerRfmScore> b)
    {
        b.ToTable("CustomerRfmScores", "crm");
        b.HasKey(x => x.UserId);

        b.Property(x => x.SegmentKey).HasMaxLength(50).IsRequired().HasDefaultValue("NewCustomer");
        b.Property(x => x.CalculatedAt).HasDefaultValueSql("sysutcdatetime()");

        // CRM-internal relation
        b.HasOne(x => x.Customer)
         .WithMany()
         .HasForeignKey(x => x.CustomerId)
         .IsRequired(false)
         .OnDelete(DeleteBehavior.SetNull);

        // Scalar indexes (No cross-schema physical FK to AspNetUsers)
        b.HasIndex(x => x.CustomerId);
        b.HasIndex(x => x.SegmentKey);
        b.HasIndex(x => new { x.RScore, x.FScore, x.MScore });
    }
}

