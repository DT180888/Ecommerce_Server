using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ECommerce_Domain.Entities;

namespace ECommerce_Infrastructure.Configurations;

public class CustomerTagConfig : IEntityTypeConfiguration<CustomerTag>
{
    public void Configure(EntityTypeBuilder<CustomerTag> b)
    {
        b.ToTable("CustomerTags", "crm");
        b.HasKey(x => x.Id);

        b.Property(x => x.Name).HasMaxLength(50).IsRequired();
        b.Property(x => x.ColorHex).HasMaxLength(20).IsRequired().HasDefaultValue("#71717A");
        b.Property(x => x.Description).HasMaxLength(255);

        b.HasIndex(x => x.Name).IsUnique();
    }
}

