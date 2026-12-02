using ECommerce_Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerce_Infrastructure.Configurations
{
    public sealed class CollectionConfig : IEntityTypeConfiguration<Collection>
    {
        public void Configure(EntityTypeBuilder<Collection> b)
        {
            b.ToTable("Collections", "ecom");
            b.HasKey(x => x.Id);

            b.Property(x => x.Name).HasMaxLength(500).IsRequired();
            b.Property(x => x.Slug).HasMaxLength(500).IsRequired();
            b.Property(x => x.Description).HasMaxLength(2000);
            b.Property(x => x.CoverImageUrl).HasMaxLength(1000);
            
            b.HasIndex(x => x.Slug).IsUnique();
        }
    }
}
