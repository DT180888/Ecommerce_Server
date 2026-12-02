using ECommerce_Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.CRM.Contracts;

/// <summary>
/// Dedicated database context interface for CRM Macro-Module.
/// Provides strictly isolated access to the crm.* schema.
/// </summary>
public interface ICrmDbContext
{
    DbSet<Customer> Customers { get; }
    DbSet<CustomerActivity> CustomerActivities { get; }
    DbSet<CustomerNote> CustomerNotes { get; }
    DbSet<CustomerTag> CustomerTags { get; }
    DbSet<UserCustomerTag> UserCustomerTags { get; }
    DbSet<SupportTicket> SupportTickets { get; }
    DbSet<TicketMessage> TicketMessages { get; }
    DbSet<RmaRequest> RmaRequests { get; }
    DbSet<UserLoyaltyProfile> UserLoyaltyProfiles { get; }
    DbSet<LoyaltyPointLedger> LoyaltyPointLedgers { get; }
    DbSet<CustomerRfmScore> CustomerRfmScores { get; }
    DbSet<AutomationTrigger> AutomationTriggers { get; }
    DbSet<CartRecoveryLog> CartRecoveryLogs { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

