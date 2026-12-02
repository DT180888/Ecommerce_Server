using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ECommerce_Domain.Entities;

namespace ECommerce_Infrastructure.Configurations;

public class AutomationTriggerConfig : IEntityTypeConfiguration<AutomationTrigger>
{
    public void Configure(EntityTypeBuilder<AutomationTrigger> b)
    {
        b.ToTable("AutomationTriggers", "crm");
        b.HasKey(x => x.Id);

        b.Property(x => x.TriggerName).HasMaxLength(100).IsRequired();
        b.Property(x => x.EventType).HasMaxLength(50).IsRequired().HasDefaultValue("Birthday");
        b.Property(x => x.Channel).HasMaxLength(20).IsRequired().HasDefaultValue("Email");
        b.Property(x => x.TemplateContent).IsRequired();
        b.Property(x => x.CouponCodeTemplate).HasMaxLength(50);
        b.Property(x => x.IsEnabled).HasDefaultValue(true);
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("sysutcdatetime()");

        b.HasIndex(x => new { x.EventType, x.IsEnabled });
    }
}

