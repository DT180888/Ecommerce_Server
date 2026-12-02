using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.AspNetCore.Identity;
using ECommerce_Domain.Entities;

namespace ECommerce_Infrastructure.Configurations;

public class CustomerConfig : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> b)
    {
        b.ToTable("Customers", "crm");
        b.HasKey(x => x.CustomerId);

        b.Property(x => x.FullName).HasMaxLength(150).IsRequired();
        b.Property(x => x.Phone).HasMaxLength(30);
        b.Property(x => x.Email).HasMaxLength(255);
        b.Property(x => x.UserId).HasMaxLength(450);
        b.Property(x => x.CustomerType).HasMaxLength(50).IsRequired().HasDefaultValue("Individual");
        b.Property(x => x.Source).HasMaxLength(50).IsRequired().HasDefaultValue("Storefront");
        b.Property(x => x.Gender).HasMaxLength(20);
        b.Property(x => x.TotalSpendMinor).HasDefaultValue(0);
        b.Property(x => x.TotalOrdersCount).HasDefaultValue(0);
        b.Property(x => x.FirstSeenAt).HasDefaultValueSql("sysutcdatetime()");
        b.Property(x => x.LastSeenAt).HasDefaultValueSql("sysutcdatetime()");
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");

        // Indexes
        b.HasIndex(x => x.Phone);
        b.HasIndex(x => x.Email);
        b.HasIndex(x => x.UserId);
        b.HasIndex(x => new { x.IsDeleted, x.LastSeenAt });

        // Internal Child relationships
        b.HasMany(c => c.Activities)
         .WithOne(a => a.Customer)
         .HasForeignKey(a => a.CustomerId)
         .OnDelete(DeleteBehavior.Cascade);

        b.HasMany(c => c.Notes)
         .WithOne(n => n.Customer)
         .HasForeignKey(n => n.CustomerId)
         .OnDelete(DeleteBehavior.SetNull);

        b.HasMany(c => c.SupportTickets)
         .WithOne(t => t.Customer)
         .HasForeignKey(t => t.CustomerId)
         .OnDelete(DeleteBehavior.SetNull);
    }
}

