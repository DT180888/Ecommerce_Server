using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ECommerce_Domain.Entities;

namespace ECommerce_Infrastructure.Configurations;

public class RmaRequestConfig : IEntityTypeConfiguration<RmaRequest>
{
    public void Configure(EntityTypeBuilder<RmaRequest> b)
    {
        b.ToTable("RmaRequests", "crm");
        b.HasKey(x => x.Id);

        b.Property(x => x.Quantity).IsRequired().HasDefaultValue(1);
        b.Property(x => x.Reason).HasMaxLength(255).IsRequired();
        b.Property(x => x.ProofImagesJson).HasMaxLength(4000);
        b.Property(x => x.ResolutionAction).HasMaxLength(50).IsRequired().HasDefaultValue("Refund");
        b.Property(x => x.Status).HasMaxLength(30).IsRequired().HasDefaultValue("PendingApproval");
        b.Property(x => x.RefundAmountMinor).HasDefaultValue(0);
        b.Property(x => x.ApprovedByAdminId).HasMaxLength(450);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");

        b.HasOne(x => x.Ticket)
         .WithMany(t => t.RmaRequests)
         .HasForeignKey(x => x.TicketId)
         .OnDelete(DeleteBehavior.Cascade);

        // Scalar indexes (No cross-schema physical FK to Orders or OrderItems)
        b.HasIndex(x => new { x.TicketId, x.Status });
        b.HasIndex(x => x.OrderId);
    }
}

