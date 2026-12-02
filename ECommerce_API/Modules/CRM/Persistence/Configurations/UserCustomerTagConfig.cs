using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.AspNetCore.Identity;
using ECommerce_Domain.Entities;

namespace ECommerce_Infrastructure.Configurations;

public class UserCustomerTagConfig : IEntityTypeConfiguration<UserCustomerTag>
{
    public void Configure(EntityTypeBuilder<UserCustomerTag> b)
    {
        b.ToTable("UserCustomerTags", "crm");
        b.HasKey(x => new { x.UserId, x.TagId });

        b.Property(x => x.UserId).HasMaxLength(450).IsRequired();
        b.Property(x => x.AssignedAt).HasDefaultValueSql("sysutcdatetime()");

        // CRM-internal relation
        b.HasOne(x => x.Tag)
         .WithMany(t => t.UserTags)
         .HasForeignKey(x => x.TagId)
         .OnDelete(DeleteBehavior.Cascade);
    }
}

