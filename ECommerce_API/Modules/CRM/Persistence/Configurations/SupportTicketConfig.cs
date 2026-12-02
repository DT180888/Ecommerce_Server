using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.AspNetCore.Identity;
using ECommerce_Domain.Entities;

namespace ECommerce_Infrastructure.Configurations;

public class SupportTicketConfig : IEntityTypeConfiguration<SupportTicket>
{
    public void Configure(EntityTypeBuilder<SupportTicket> b)
    {
        b.ToTable("SupportTickets", "crm");
        b.HasKey(x => x.Id);

        b.Property(x => x.TicketCode).HasMaxLength(30).IsRequired();
        b.Property(x => x.UserId).HasMaxLength(450);
        b.Property(x => x.Subject).HasMaxLength(255).IsRequired();
        b.Property(x => x.Category).HasMaxLength(50).IsRequired().HasDefaultValue("GeneralInquiry");
        b.Property(x => x.Priority).HasMaxLength(20).IsRequired().HasDefaultValue("Normal");
        b.Property(x => x.Status).HasMaxLength(30).IsRequired().HasDefaultValue("Open");
        b.Property(x => x.AssignedAdminId).HasMaxLength(450);
        b.Property(x => x.OrderNumber).HasMaxLength(100);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");

        b.HasOne(x => x.Customer)
         .WithMany(c => c.SupportTickets)
         .HasForeignKey(x => x.CustomerId)
         .IsRequired(false)
         .OnDelete(DeleteBehavior.SetNull);

        b.HasIndex(x => x.TicketCode).IsUnique();
        b.HasIndex(x => new { x.UserId, x.Status });
        b.HasIndex(x => new { x.CustomerId, x.Status });
        b.HasIndex(x => new { x.Status, x.Priority, x.CreatedAt });
        b.HasIndex(x => x.OrderId);
        b.HasIndex(x => x.OrderNumber);
    }
}

