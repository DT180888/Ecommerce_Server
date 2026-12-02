using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Models;
using ECommerce_API.Common.Security;
using ECommerce_Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Crm.Features.Loyalty
{
    public static class GetLoyaltyProfile
    {
        public sealed record LoyaltyProfileDto(
            string UserId,
            int PointsBalance,
            int LifetimePointsEarned,
            string CurrentTier,
            double TierMultiplier,
            long AnnualSpendMinor,
            string? NextTier,
            long? SpendNeededForNextTierMinor,
            double? ProgressToNextTierPercent,
            DateTime? TierExpiresAt,
            DateTime UpdatedAt
        );

        public sealed record LoyaltyLedgerItemDto(
            long Id,
            long? OrderId,
            int PointsDelta,
            int BalanceAfter,
            string SourceType,
            string Description,
            string? CreatedByAdminId,
            DateTime CreatedAt
        );

        public sealed record PagedLedgerResponse(
            IEnumerable<LoyaltyLedgerItemDto> Items,
            int Page,
            int PageSize,
            long Total
        );

        public sealed record CustomerLoyaltyDashboardResponse(
            LoyaltyProfileDto Profile,
            IEnumerable<LoyaltyLedgerItemDto> RecentLedger
        );

        // --- 1. ADMIN GET PROFILE ---
        public sealed record AdminGetProfileQuery(string UserId) : IRequest<LoyaltyProfileDto>;

        internal sealed class AdminGetProfileHandler(IApplicationDbContext db) : IRequestHandler<AdminGetProfileQuery, LoyaltyProfileDto>
        {
            public async Task<LoyaltyProfileDto> Handle(AdminGetProfileQuery q, CancellationToken ct)
            {
                var profile = await db.UserLoyaltyProfiles
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.UserId == q.UserId, ct);

                var tier = profile?.CurrentTier ?? "Standard";
                var annualSpend = profile?.AnnualSpendMinor ?? 0;
                var multiplier = LoyaltyEngine.GetTierMultiplier(tier);

                string? nextTier = null;
                long? spendNeeded = null;
                double? progress = null;

                if (tier.Equals("Standard", StringComparison.OrdinalIgnoreCase))
                {
                    nextTier = "Silver";
                    spendNeeded = Math.Max(0, LoyaltyEngine.SilverThresholdMinor - annualSpend);
                    progress = Math.Min(100.0, Math.Round((double)annualSpend / LoyaltyEngine.SilverThresholdMinor * 100.0, 1));
                }
                else if (tier.Equals("Silver", StringComparison.OrdinalIgnoreCase))
                {
                    nextTier = "Gold";
                    spendNeeded = Math.Max(0, LoyaltyEngine.GoldThresholdMinor - annualSpend);
                    progress = Math.Min(100.0, Math.Round((double)annualSpend / LoyaltyEngine.GoldThresholdMinor * 100.0, 1));
                }
                else if (tier.Equals("Gold", StringComparison.OrdinalIgnoreCase))
                {
                    nextTier = "Diamond";
                    spendNeeded = Math.Max(0, LoyaltyEngine.DiamondThresholdMinor - annualSpend);
                    progress = Math.Min(100.0, Math.Round((double)annualSpend / LoyaltyEngine.DiamondThresholdMinor * 100.0, 1));
                }

                return new LoyaltyProfileDto(
                    UserId: q.UserId,
                    PointsBalance: profile?.PointsBalance ?? 0,
                    LifetimePointsEarned: profile?.LifetimePointsEarned ?? 0,
                    CurrentTier: tier,
                    TierMultiplier: multiplier,
                    AnnualSpendMinor: annualSpend,
                    NextTier: nextTier,
                    SpendNeededForNextTierMinor: spendNeeded,
                    ProgressToNextTierPercent: progress,
                    TierExpiresAt: profile?.TierExpiresAt,
                    UpdatedAt: profile?.UpdatedAt ?? DateTime.UtcNow
                );
            }
        }

        // --- 2. GET PAGINATED LEDGER ---
        public sealed record GetLedgerQuery(string UserId, int Page = 1, int PageSize = 20) : IRequest<PagedLedgerResponse>;

        internal sealed class GetLedgerHandler(IApplicationDbContext db) : IRequestHandler<GetLedgerQuery, PagedLedgerResponse>
        {
            public async Task<PagedLedgerResponse> Handle(GetLedgerQuery q, CancellationToken ct)
            {
                var query = db.LoyaltyPointLedgers
                    .AsNoTracking()
                    .Where(l => l.UserId == q.UserId);

                var total = await query.CountAsync(ct);

                var page = Math.Max(1, q.Page);
                var pageSize = Math.Clamp(q.PageSize, 1, 100);

                var items = await query
                    .OrderByDescending(l => l.CreatedAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(l => new LoyaltyLedgerItemDto(
                        l.Id,
                        l.OrderId,
                        l.PointsDelta,
                        l.BalanceAfter,
                        l.SourceType,
                        l.Description,
                        l.CreatedByAdminId,
                        l.CreatedAt
                    ))
                    .ToListAsync(ct);

                return new PagedLedgerResponse(items, page, pageSize, total);
            }
        }

        // --- 3. CUSTOMER PORTAL (ME) ---
        public sealed record CustomerPortalQuery(string UserId) : IRequest<CustomerLoyaltyDashboardResponse>;

        internal sealed class CustomerPortalHandler(IApplicationDbContext db, ISender mediator) : IRequestHandler<CustomerPortalQuery, CustomerLoyaltyDashboardResponse>
        {
            public async Task<CustomerLoyaltyDashboardResponse> Handle(CustomerPortalQuery q, CancellationToken ct)
            {
                var profile = await mediator.Send(new AdminGetProfileQuery(q.UserId), ct);

                var recentLedger = await db.LoyaltyPointLedgers
                    .AsNoTracking()
                    .Where(l => l.UserId == q.UserId)
                    .OrderByDescending(l => l.CreatedAt)
                    .Take(10)
                    .Select(l => new LoyaltyLedgerItemDto(
                        l.Id,
                        l.OrderId,
                        l.PointsDelta,
                        l.BalanceAfter,
                        l.SourceType,
                        l.Description,
                        null,
                        l.CreatedAt
                    ))
                    .ToListAsync(ct);

                return new CustomerLoyaltyDashboardResponse(profile, recentLedger);
            }
        }

        // --- ENDPOINTS REGISTRATION ---
        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                // Admin Loyalty Profile
                app.MapGet("api/v1/admin/loyalty/users/{userId}", async (
                    string userId,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var result = await mediator.Send(new AdminGetProfileQuery(userId), ct);
                    return Results.Ok(ApiResponse.Success(result));
                })
                .WithTags("Admin CRM - Loyalty")
                .WithName("AdminGetLoyaltyProfile")
                .RequireAnyPermission(Permissions.Crm.ViewLoyalty, Permissions.Crm.ViewProfile360);

                // Admin Loyalty Ledger
                app.MapGet("api/v1/admin/loyalty/users/{userId}/ledger", async (
                    string userId,
                    int? page,
                    int? pageSize,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var result = await mediator.Send(new GetLedgerQuery(userId, page ?? 1, pageSize ?? 20), ct);
                    return Results.Ok(ApiResponse.Success(result));
                })
                .WithTags("Admin CRM - Loyalty")
                .WithName("AdminGetLoyaltyLedger")
                .RequireAnyPermission(Permissions.Crm.ViewLoyalty, Permissions.Crm.ViewProfile360);

                // Customer Portal (Me)
                app.MapGet("api/v1/me/loyalty", async (
                    IUserContext userContext,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var userId = userContext.UserId;
                    if (string.IsNullOrWhiteSpace(userId))
                        return Results.Unauthorized();

                    var result = await mediator.Send(new CustomerPortalQuery(userId), ct);
                    return Results.Ok(ApiResponse.Success(result));
                })
                .WithTags("Customer Portal - Loyalty")
                .WithName("GetMyLoyaltyDashboard")
                .RequireAuthorization();
            }
        }
    }
}

