using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.AspNetCore.Identity;
using ECommerce_Domain.Entities;

namespace ECommerce_Infrastructure.Configurations;

public class CustomerNoteConfig : IEntityTypeConfiguration<CustomerNote>
{
    public void Configure(EntityTypeBuilder<CustomerNote> b)
    {
        b.ToTable("CustomerNotes", "crm");
        b.HasKey(x => x.Id);

        b.Property(x => x.UserId).HasMaxLength(450);
        b.Property(x => x.AuthorAdminId).HasMaxLength(450).IsRequired();
        b.Property(x => x.AuthorName).HasMaxLength(150).IsRequired();
        b.Property(x => x.Content).HasMaxLength(2000).IsRequired();
        b.Property(x => x.Category).HasMaxLength(50).IsRequired().HasDefaultValue("General");
        b.Property(x => x.IsPinned).HasDefaultValue(false);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");

        // CRM-internal relation
        b.HasOne(x => x.Customer)
         .WithMany(c => c.Notes)
         .HasForeignKey(x => x.CustomerId)
         .IsRequired(false)
         .OnDelete(DeleteBehavior.SetNull);

        // Scalar indexes (No cross-schema physical FK to AspNetUsers)
        b.HasIndex(x => new { x.UserId, x.IsPinned, x.CreatedAt });
        b.HasIndex(x => new { x.CustomerId, x.IsPinned, x.CreatedAt });
    }
}

