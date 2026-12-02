using ECommerce_Application.Common.Interfaces;
using ECommerce_Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Crm.Features.Loyalty
{
    public static class LoyaltyEngine
    {
        public const long SilverThresholdMinor = 5_000_000;
        public const long GoldThresholdMinor = 15_000_000;
        public const long DiamondThresholdMinor = 30_000_000;

        public static double GetTierMultiplier(string tier) => tier.ToLowerInvariant() switch
        {
            "silver" => 1.2,
            "gold" => 1.5,
            "diamond" => 2.0,
            _ => 1.0 // Standard
        };

        public static string EvaluateTier(long annualSpendMinor)
        {
            if (annualSpendMinor >= DiamondThresholdMinor) return "Diamond";
            if (annualSpendMinor >= GoldThresholdMinor) return "Gold";
            if (annualSpendMinor >= SilverThresholdMinor) return "Silver";
            return "Standard";
        }

        public static async Task AddPointsForCompletedOrderAsync(
            IApplicationDbContext db,
            Order order,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(order.UserId)) return;

            // Prevent duplicate awarding
            var alreadyAwarded = await db.LoyaltyPointLedgers
                .AnyAsync(l => l.OrderId == order.OrderId && l.SourceType == "OrderPurchase", ct);

            if (alreadyAwarded) return;

            var profile = await db.UserLoyaltyProfiles
                .FirstOrDefaultAsync(p => p.UserId == order.UserId, ct);

            var now = DateTime.UtcNow;

            if (profile is null)
            {
                profile = new UserLoyaltyProfile
                {
                    UserId = order.UserId,
                    PointsBalance = 0,
                    LifetimePointsEarned = 0,
                    CurrentTier = "Standard",
                    AnnualSpendMinor = 0,
                    UpdatedAt = now
                };
                db.UserLoyaltyProfiles.Add(profile);
            }

            var spendMinor = order.TotalMinor ?? 0;
            var multiplier = GetTierMultiplier(profile.CurrentTier);
            var basePoints = (int)Math.Floor(spendMinor / 10000.0);
            var earnedPoints = (int)Math.Round(basePoints * multiplier);

            if (earnedPoints <= 0) earnedPoints = 1; // Minimum 1 point for order

            profile.PointsBalance += earnedPoints;
            profile.LifetimePointsEarned += earnedPoints;
            profile.AnnualSpendMinor += spendMinor;

            // Evaluate tier elevation
            var newTier = EvaluateTier(profile.AnnualSpendMinor);
            profile.CurrentTier = newTier;
            profile.UpdatedAt = now;

            var ledger = new LoyaltyPointLedger
            {
                UserId = order.UserId,
                OrderId = order.OrderId,
                PointsDelta = earnedPoints,
                BalanceAfter = profile.PointsBalance,
                SourceType = "OrderPurchase",
                Description = $"Tích lũy điểm khi hoàn tất đơn hàng #{order.OrderNumber} (Hạng {profile.CurrentTier} x{multiplier:F1})",
                CreatedAt = now
            };

            db.LoyaltyPointLedgers.Add(ledger);
            await db.SaveChangesAsync(ct);
        }
    }
}

