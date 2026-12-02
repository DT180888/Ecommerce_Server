using ECommerce_API.Modules.CRM.Contracts;
using ECommerce_Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System;

namespace ECommerce_API.Modules.CRM.Persistence;

/// <summary>
/// Dedicated DbContext for CRM Macro-Module (Level 2 Multi-DbContext Architecture).
/// Manages all entities in the 'crm' schema. Completely decoupled from Storefront/Commerce tables.
/// Ready for immediate extraction into a standalone Microservice/SaaS.
/// </summary>
public class CrmDbContext : DbContext, ICrmDbContext
{
    public CrmDbContext(DbContextOptions<CrmDbContext> options)
        : base(options)
    {
    }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerActivity> CustomerActivities => Set<CustomerActivity>();
    public DbSet<CustomerNote> CustomerNotes => Set<CustomerNote>();
    public DbSet<CustomerTag> CustomerTags => Set<CustomerTag>();
    public DbSet<UserCustomerTag> UserCustomerTags => Set<UserCustomerTag>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<TicketMessage> TicketMessages => Set<TicketMessage>();
    public DbSet<RmaRequest> RmaRequests => Set<RmaRequest>();
    public DbSet<UserLoyaltyProfile> UserLoyaltyProfiles => Set<UserLoyaltyProfile>();
    public DbSet<LoyaltyPointLedger> LoyaltyPointLedgers => Set<LoyaltyPointLedger>();
    public DbSet<CustomerRfmScore> CustomerRfmScores => Set<CustomerRfmScore>();
    public DbSet<AutomationTrigger> AutomationTriggers => Set<AutomationTrigger>();
    public DbSet<CartRecoveryLog> CartRecoveryLogs => Set<CartRecoveryLog>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        // All CRM tables live strictly in schema 'crm'
        b.HasDefaultSchema("crm");

        // UTC DateTime conversion
        var dateTimeConverter = new ValueConverter<DateTime, DateTime>(
            v => v,
            v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

        var nullableDateTimeConverter = new ValueConverter<DateTime?, DateTime?>(
            v => v,
            v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);

        foreach (var entityType in b.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(DateTime))
                {
                    property.SetValueConverter(dateTimeConverter);
                }
                else if (property.ClrType == typeof(DateTime?))
                {
                    property.SetValueConverter(nullableDateTimeConverter);
                }
            }
        }

        // Apply Configurations from assembly
        b.ApplyConfigurationsFromAssembly(typeof(CrmDbContext).Assembly,
            t => t.Namespace != null && t.Namespace.Contains("Configurations") &&
                 (t.Name.Contains("Customer") || t.Name.Contains("Ticket") || t.Name.Contains("Loyalty") ||
                  t.Name.Contains("Rma") || t.Name.Contains("Automation") || t.Name.Contains("CartRecovery")));
    }
}

