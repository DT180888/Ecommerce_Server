using ECommerce_Application.Common.Interfaces;
using ECommerce_Domain.Entities;
using ECommerce_Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Crm.Features.Rfm
{
    public static class RfmCalculationEngine
    {
        public static int CalculateRScore(int recencyDays)
        {
            if (recencyDays <= 30) return 5;
            if (recencyDays <= 60) return 4;
            if (recencyDays <= 120) return 3;
            if (recencyDays <= 240) return 2;
            return 1;
        }

        public static int CalculateFScore(int orderCount)
        {
            if (orderCount >= 10) return 5;
            if (orderCount >= 6) return 4;
            if (orderCount >= 3) return 3;
            if (orderCount >= 2) return 2;
            return 1;
        }

        public static int CalculateMScore(long totalSpendMinor)
        {
            if (totalSpendMinor >= 20_000_000) return 5;
            if (totalSpendMinor >= 10_000_000) return 4;
            if (totalSpendMinor >= 5_000_000) return 3;
            if (totalSpendMinor >= 2_000_000) return 2;
            return 1;
        }

        public static string AssignSegment(int r, int f, int m)
        {
            if (r >= 4 && f >= 4 && m >= 4) return "Champions";
            if (f >= 3 && r >= 3) return "Loyal";
            if (r >= 4 && f <= 2 && m >= 3) return "Potential";
            if (r >= 4 && f == 1) return "NewCustomers";
            if (r >= 3 && f <= 2 && m <= 2) return "Promising";
            if (r <= 2 && f >= 3) return "AtRisk";
            if (r <= 2 && f <= 2 && m >= 2) return "Hibernating";
            if (r == 1 && f == 1) return "Lost";
            return "Promising";
        }

        public static async Task<int> RecalculateAllAsync(IApplicationDbContext db, CancellationToken ct = default)
        {
            var now = DateTime.UtcNow;
            var oneYearAgo = now.AddDays(-365);

            // Fetch completed/delivered orders in the last 12 months with a registered user
            var eligibleOrders = await db.Orders
                .AsNoTracking()
                .Where(o => o.UserId != null &&
                            (o.Status == (byte)OrderStatus.Completed || o.Status == (byte)OrderStatus.Delivered) &&
                            o.CreatedAt >= oneYearAgo)
                .Select(o => new
                {
                    UserId = o.UserId!,
                    o.CreatedAt,
                    TotalMinor = o.TotalMinor ?? 0
                })
                .ToListAsync(ct);

            if (!eligibleOrders.Any()) return 0;

            // Group by user
            var userGroups = eligibleOrders
                .GroupBy(o => o.UserId)
                .Select(g => new
                {
                    UserId = g.Key,
                    LastOrderDate = g.Max(x => x.CreatedAt),
                    OrderCount = g.Count(),
                    TotalSpendMinor = g.Sum(x => x.TotalMinor)
                })
                .ToList();

            var existingScores = await db.CustomerRfmScores
                .ToDictionaryAsync(s => s.UserId, ct);

            foreach (var ug in userGroups)
            {
                var recencyDays = Math.Max(0, (int)(now - ug.LastOrderDate).TotalDays);
                var rScore = CalculateRScore(recencyDays);
                var fScore = CalculateFScore(ug.OrderCount);
                var mScore = CalculateMScore(ug.TotalSpendMinor);
                var segmentKey = AssignSegment(rScore, fScore, mScore);

                if (existingScores.TryGetValue(ug.UserId, out var existing))
                {
                    existing.LastOrderDate = ug.LastOrderDate;
                    existing.RecencyDays = recencyDays;
                    existing.OrderCount = ug.OrderCount;
                    existing.TotalSpendMinor = ug.TotalSpendMinor;
                    existing.RScore = rScore;
                    existing.FScore = fScore;
                    existing.MScore = mScore;
                    existing.SegmentKey = segmentKey;
                    existing.CalculatedAt = now;
                }
                else
                {
                    var newScore = new CustomerRfmScore
                    {
                        UserId = ug.UserId,
                        LastOrderDate = ug.LastOrderDate,
                        RecencyDays = recencyDays,
                        OrderCount = ug.OrderCount,
                        TotalSpendMinor = ug.TotalSpendMinor,
                        RScore = rScore,
                        FScore = fScore,
                        MScore = mScore,
                        SegmentKey = segmentKey,
                        CalculatedAt = now
                    };
                    db.CustomerRfmScores.Add(newScore);
                }
            }

            await db.SaveChangesAsync(ct);
            return userGroups.Count;
        }
    }
}

