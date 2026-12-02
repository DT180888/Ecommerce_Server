using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ECommerce_Domain.Entities;

namespace ECommerce_Infrastructure.Configurations
{
    public class OrderConfig : IEntityTypeConfiguration<Order>
    {
        public void Configure(EntityTypeBuilder<Order> b)
        {
            b.ToTable("Orders", "ecom");
            b.HasKey(o => o.OrderId);

            // Unique code
            b.Property(o => o.OrderNumber).IsRequired().HasMaxLength(50);
            b.HasIndex(o => o.OrderNumber).IsUnique();

            // Index for Stats & Date Range queries
            b.HasIndex(o => new { o.CreatedAt, o.Status })
             .HasDatabaseName("IX_Orders_CreatedAt_Status")
             .IncludeProperties(o => new { o.TotalMinor, o.UserId });

            // Concurrency
            b.Property(o => o.RowVersion).IsRowVersion();

            // ===== Quan he BillTo/ShipTo =====
            b.HasOne(o => o.BillToAddress)
             .WithMany(a => a.OrderBillToAddresses)
             .HasForeignKey(o => o.BillToAddressId)
             .HasConstraintName("FK_Orders_BillToAddress")
             .OnDelete(DeleteBehavior.Restrict);

            b.HasOne(o => o.ShipToAddress)
             .WithMany(a => a.OrderShipToAddresses)
             .HasForeignKey(o => o.ShipToAddressId)
             .HasConstraintName("FK_Orders_ShipToAddress")
             .OnDelete(DeleteBehavior.Restrict);

            // ===== Composition Cascade Delete =====
            b.HasMany(o => o.OrderItems)
             .WithOne(oi => oi.Order)
             .HasForeignKey(oi => oi.OrderId)
             .OnDelete(DeleteBehavior.Cascade);

            b.HasMany(o => o.Payments)
             .WithOne(p => p.Order)
             .HasForeignKey(p => p.OrderId)
             .OnDelete(DeleteBehavior.Cascade);

            b.HasMany(o => o.Shipments)
             .WithOne(s => s.Order)
             .HasForeignKey(s => s.OrderId)
             .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(o => o.CustomerId);

            // Fields
            b.Property(o => o.AppliedPromotionCode).HasMaxLength(100);
            b.Property(o => o.AppliedCouponCode).HasMaxLength(100);

            b.Property(o => o.SubtotalMinor).IsRequired();
            b.Property(o => o.TotalMinor).IsRequired(false);
        }
    }
}
