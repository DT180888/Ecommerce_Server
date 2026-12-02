using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ECommerce_Domain.Entities;

namespace ECommerce_Infrastructure.Configurations;

public class TicketMessageConfig : IEntityTypeConfiguration<TicketMessage>
{
    public void Configure(EntityTypeBuilder<TicketMessage> b)
    {
        b.ToTable("TicketMessages", "crm");
        b.HasKey(x => x.Id);

        b.Property(x => x.SenderType).HasMaxLength(20).IsRequired().HasDefaultValue("Customer");
        b.Property(x => x.SenderId).HasMaxLength(450).IsRequired();
        b.Property(x => x.SenderName).HasMaxLength(150).IsRequired();
        b.Property(x => x.Message).IsRequired();
        b.Property(x => x.AttachmentsJson).HasMaxLength(4000);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");

        b.HasOne(x => x.Ticket)
         .WithMany(t => t.Messages)
         .HasForeignKey(x => x.TicketId)
         .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(x => new { x.TicketId, x.CreatedAt });
    }
}

