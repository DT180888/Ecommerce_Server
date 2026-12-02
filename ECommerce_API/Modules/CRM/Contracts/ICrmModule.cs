using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Crm.Contracts;

public sealed record CustomerLoyaltySummaryDto(
    string UserId,
    int PointsBalance,
    int LifetimePointsEarned,
    string CurrentTier,
    decimal DiscountPercent
);

public sealed record CustomerRfmSummaryDto(
    string UserId,
    int RScore,
    int FScore,
    int MScore,
    string SegmentKey
);

public interface ICrmModule
{
    Task<CustomerLoyaltySummaryDto?> GetCustomerLoyaltyAsync(string userId, CancellationToken ct = default);
    Task<CustomerRfmSummaryDto?> GetCustomerRfmScoreAsync(string userId, CancellationToken ct = default);
    Task<List<string>> GetCustomerTagNamesAsync(string userId, CancellationToken ct = default);
}
