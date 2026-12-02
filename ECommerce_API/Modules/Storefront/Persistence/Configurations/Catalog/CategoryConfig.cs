using ECommerce_Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerce_Infrastructure.Configurations
{
    public sealed class CategoryConfig : IEntityTypeConfiguration<Category>
    {
        public void Configure(EntityTypeBuilder<Category> builder)
        {
            builder.ToTable("Categories", "ecom"); // schema ecom

            builder.HasKey(c => c.CategoryId);

            builder.Property(c => c.CategoryId)
                   .ValueGeneratedOnAdd();

            builder.Property(c => c.Name)
                   .IsRequired()
                   .HasMaxLength(200);

            builder.Property(x => x.IsFeatured)
            .HasDefaultValue(false) // M?c d?nh là không n?i b?t
            .IsRequired();
            builder.Property(x => x.ImageUrl)
                .HasMaxLength(500) // Gi?i h?n d? dài URL n?u c?n
                .IsRequired(false);

            builder.Property(c => c.Slug)
                   .IsRequired()
                   .HasMaxLength(200);

            builder.Property(c => c.IsDeleted)
                   .HasDefaultValue(false);

            builder.Property(c => c.CreatedAt)
                   // .HasColumnType("datetime") // Không c?n thi?t, DateTime m?c d?nh là datetime2 ho?c datetime
                   .HasDefaultValueSql("GETDATE()"); // Ho?c "GETUTCDATE()" tùy theo nhu c?u c?a b?n

            builder.Property(c => c.UpdatedAt)
                   // .HasColumnType("datetime") // Không c?n thi?t
                   .IsRequired(false);

            builder.Property(c => c.RowVersion)
                   .IsRowVersion();

            // ---- Self reference ----
            builder.HasOne(c => c.Parent)
                   .WithMany(p => p.Children)
                   .HasForeignKey(c => c.ParentId)
                   .IsRequired(false)
                   .OnDelete(DeleteBehavior.Restrict);


            // ---- Indexes ----
            builder.HasIndex(c => c.Name)
                   .IsUnique();

            builder.HasIndex(c => c.Slug)
                   .IsUnique();

            // Optional: l?c theo IsDeleted cho query
            builder.HasQueryFilter(c => !c.IsDeleted);
        }
    }
}
