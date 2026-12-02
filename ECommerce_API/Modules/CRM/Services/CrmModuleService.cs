using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ECommerce_API.Common.Extensions;
using ECommerce_API.Modules.Crm.Contracts;
using ECommerce_Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ECommerce_API.Modules.Crm.Services;

[RegisterScoped]
public class CrmModuleService(IApplicationDbContext db) : ICrmModule
{
    public async Task<CustomerLoyaltySummaryDto?> GetCustomerLoyaltyAsync(string userId, CancellationToken ct = default)
    {
        var profile = await db.UserLoyaltyProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId, ct);

        if (profile == null) return null;

        var discountPercent = profile.CurrentTier switch
        {
            "Diamond" => 10m,
            "Gold" => 7m,
            "Silver" => 5m,
            _ => 0m
        };

        return new CustomerLoyaltySummaryDto(
            profile.UserId,
            profile.PointsBalance,
            profile.LifetimePointsEarned,
            profile.CurrentTier,
            discountPercent
        );
    }

    public async Task<CustomerRfmSummaryDto?> GetCustomerRfmScoreAsync(string userId, CancellationToken ct = default)
    {
        var rfm = await db.CustomerRfmScores
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.UserId == userId, ct);

        if (rfm == null) return null;

        return new CustomerRfmSummaryDto(
            rfm.UserId,
            rfm.RScore,
            rfm.FScore,
            rfm.MScore,
            rfm.SegmentKey
        );
    }

    public async Task<List<string>> GetCustomerTagNamesAsync(string userId, CancellationToken ct = default)
    {
        return await db.UserCustomerTags
            .Where(ut => ut.UserId == userId)
            .Select(ut => ut.Tag.Name)
            .ToListAsync(ct);
    }
}
