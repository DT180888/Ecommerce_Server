using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ECommerce_Domain.Entities;

namespace ECommerce_Infrastructure.Configurations;

public class CustomerActivityConfig : IEntityTypeConfiguration<CustomerActivity>
{
    public void Configure(EntityTypeBuilder<CustomerActivity> b)
    {
        b.ToTable("CustomerActivities", "crm");
        b.HasKey(x => x.Id);

        b.Property(x => x.CustomerId).IsRequired();
        b.Property(x => x.UserId).HasMaxLength(450);
        b.Property(x => x.EventType).HasMaxLength(50).IsRequired();
        b.Property(x => x.Title).HasMaxLength(255).IsRequired();
        b.Property(x => x.Description).HasMaxLength(1000);
        b.Property(x => x.MetadataJson).HasMaxLength(4000);
        b.Property(x => x.PerformedBy).HasMaxLength(150);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");

        // Indexes for lightning-fast timeline queries
        b.HasIndex(x => new { x.CustomerId, x.CreatedAt });
        b.HasIndex(x => new { x.EventType, x.CreatedAt });
        b.HasIndex(x => x.UserId);

        b.HasOne(x => x.Customer)
         .WithMany(c => c.Activities)
         .HasForeignKey(x => x.CustomerId)
         .OnDelete(DeleteBehavior.Cascade);
    }
}

