using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Models;
using ECommerce_API.Common.Security;
using ECommerce_Application.Common.Interfaces;
using ECommerce_Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Crm.Features.Customer360
{
    public static class GetCustomer360
    {
        public sealed record Query(string UserId) : IRequest<Customer360Response>;

        public sealed record Customer360Response(
            CustomerProfileDto Profile,
            CustomerMetricsDto Metrics,
            CustomerLoyaltySummaryDto? Loyalty,
            CustomerRfmSummaryDto? Rfm,
            IEnumerable<CustomerTagDto> Tags,
            IEnumerable<RecentOrderDto> RecentOrders,
            IEnumerable<CustomerAddressDto> Addresses,
            IEnumerable<CustomerVoucherDto> AvailableVouchers,
            IEnumerable<CustomerNoteDto> PinnedNotes,
            IEnumerable<CustomerActivityDto> Activities
        );

        public sealed record CustomerActivityDto(
            long Id,
            string EventType,
            string Title,
            string? Description,
            string? MetadataJson,
            string? PerformedBy,
            DateTime CreatedAt
        );

        public sealed record CustomerRfmSummaryDto(
            string SegmentKey,
            int RScore,
            int FScore,
            int MScore,
            int RecencyDays,
            DateTime CalculatedAt
        );

        public sealed record CustomerLoyaltySummaryDto(
            int PointsBalance,
            int LifetimePointsEarned,
            string CurrentTier,
            double TierMultiplier,
            long AnnualSpendMinor
        );

        public sealed record CustomerProfileDto(
            string UserId,
            string? Email,
            string? FullName,
            string? Phone,
            DateOnly? DateOfBirth,
            DateTime CreatedAt,
            bool IsEmailConfirmed,
            bool IsLocked
        );

        public sealed record CustomerMetricsDto(
            long LifetimeSpendMinor,
            int TotalOrderCount,
            int CompletedOrderCount,
            int CancelledOrderCount,
            long AovMinor,
            DateTime? LastOrderDate
        );

        public sealed record CustomerTagDto(
            int TagId,
            string Name,
            string ColorHex,
            string? Description
        );

        public sealed record RecentOrderDto(
            long OrderId,
            string OrderNumber,
            byte Status,
            string StatusText,
            long TotalMinor,
            int ItemCount,
            DateTime CreatedAt
        );

        public sealed record CustomerAddressDto(
            long AddressId,
            string RecipientName,
            string? Phone,
            string FullAddress,
            bool IsDefault
        );

        public sealed record CustomerVoucherDto(
            int CouponId,
            string Code,
            string PromotionName,
            byte DiscountType,
            int DiscountValue,
            DateTime? ExpiresAt
        );

        public sealed record CustomerNoteDto(
            long Id,
            string AuthorAdminId,
            string AuthorName,
            string Content,
            string Category,
            bool IsPinned,
            DateTime CreatedAt
        );

        internal sealed class Handler(
            IApplicationDbContext db,
            UserManager<IdentityUser> userManager
        ) : IRequestHandler<Query, Customer360Response>
        {
            public async Task<Customer360Response> Handle(Query q, CancellationToken ct)
            {
                var user = await userManager.FindByIdAsync(q.UserId);
                if (user is null)
                {
                    throw new KeyNotFoundException($"Không tìm thấy khách hàng với ID '{q.UserId}'.");
                }

                var profile = await db.UserProfiles
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.UserId == q.UserId, ct);

                var isLocked = user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow;

                var profileDto = new CustomerProfileDto(
                    user.Id,
                    user.Email,
                    profile?.FullName,
                    profile?.Phone ?? user.PhoneNumber,
                    profile?.DateOfBirth,
                    profile?.CreatedAt ?? DateTime.UtcNow,
                    user.EmailConfirmed,
                    isLocked
                );

                // Orders
                var orders = await db.Orders
                    .AsNoTracking()
                    .Include(o => o.OrderItems)
                    .Where(o => o.UserId == q.UserId)
                    .OrderByDescending(o => o.CreatedAt)
                    .ToListAsync(ct);

                var completedOrders = orders.Where(o =>
                    o.Status == (byte)OrderStatus.Completed ||
                    o.Status == (byte)OrderStatus.Delivered
                ).ToList();

                var cancelledOrders = orders.Where(o => o.Status == (byte)OrderStatus.Cancelled).ToList();

                var lifetimeSpendMinor = completedOrders.Sum(o => o.TotalMinor ?? 0);
                var aovMinor = completedOrders.Count > 0 ? lifetimeSpendMinor / completedOrders.Count : 0;
                var lastOrderDate = orders.FirstOrDefault()?.CreatedAt;

                var metricsDto = new CustomerMetricsDto(
                    LifetimeSpendMinor: lifetimeSpendMinor,
                    TotalOrderCount: orders.Count,
                    CompletedOrderCount: completedOrders.Count,
                    CancelledOrderCount: cancelledOrders.Count,
                    AovMinor: aovMinor,
                    LastOrderDate: lastOrderDate
                );

                // Recent Orders (top 8)
                var recentOrders = orders.Take(8).Select(o => new RecentOrderDto(
                    OrderId: o.OrderId,
                    OrderNumber: o.OrderNumber,
                    Status: o.Status,
                    StatusText: ((OrderStatus)o.Status).ToString(),
                    TotalMinor: o.TotalMinor ?? 0,
                    ItemCount: o.OrderItems.Sum(i => i.Qty),
                    CreatedAt: o.CreatedAt
                )).ToList();

                // Addresses
                var addresses = await db.UserAddresses
                    .AsNoTracking()
                    .Where(a => a.UserId == q.UserId && !a.IsDeleted)
                    .OrderByDescending(a => a.IsDefault)
                    .ThenByDescending(a => a.CreatedAt)
                    .Select(a => new CustomerAddressDto(
                        a.AddressId,
                        a.RecipientName,
                        a.Phone,
                        $"{a.Line1}{(string.IsNullOrWhiteSpace(a.Line2) ? "" : ", " + a.Line2)}, {a.City}{(string.IsNullOrWhiteSpace(a.State) ? "" : ", " + a.State)}, {a.Country}",
                        a.IsDefault
                    ))
                    .ToListAsync(ct);

                // Vouchers
                var now = DateTime.UtcNow;
                var vouchers = await db.Coupons
                    .AsNoTracking()
                    .Include(c => c.Promotion)
                    .Where(c => c.OwnerId == q.UserId && !c.IsRedeemed && c.Promotion.IsActive &&
                                (!c.Promotion.EndsAt.HasValue || c.Promotion.EndsAt.Value >= now))
                    .OrderBy(c => c.Promotion.EndsAt)
                    .Select(c => new CustomerVoucherDto(
                        c.CouponId,
                        c.Code,
                        c.Promotion.Name,
                        c.Promotion.Type,
                        c.Promotion.Value,
                        c.Promotion.EndsAt
                    ))
                    .ToListAsync(ct);

                // Tags
                var tags = await db.UserCustomerTags
                    .AsNoTracking()
                    .Include(ut => ut.Tag)
                    .Where(ut => ut.UserId == q.UserId)
                    .Select(ut => new CustomerTagDto(
                        ut.Tag.Id,
                        ut.Tag.Name,
                        ut.Tag.ColorHex,
                        ut.Tag.Description
                    ))
                    .ToListAsync(ct);

                // Pinned Notes
                var pinnedNotes = await db.CustomerNotes
                    .AsNoTracking()
                    .Where(n => n.UserId == q.UserId && n.IsPinned)
                    .OrderByDescending(n => n.CreatedAt)
                    .Take(5)
                    .Select(n => new CustomerNoteDto(
                        n.Id,
                        n.AuthorAdminId,
                        n.AuthorName,
                        n.Content,
                        n.Category,
                        n.IsPinned,
                        n.CreatedAt
                    ))
                    .ToListAsync(ct);

                // Enterprise Activity Stream (Timeline)
                var activities = await db.CustomerActivities
                    .AsNoTracking()
                    .Where(a => a.UserId == q.UserId)
                    .OrderByDescending(a => a.CreatedAt)
                    .Take(30)
                    .Select(a => new CustomerActivityDto(
                        a.Id,
                        a.EventType,
                        a.Title,
                        a.Description,
                        a.MetadataJson,
                        a.PerformedBy,
                        a.CreatedAt
                    ))
                    .ToListAsync(ct);

                // Loyalty
                var loyaltyProfile = await db.UserLoyaltyProfiles
                    .AsNoTracking()
                    .FirstOrDefaultAsync(lp => lp.UserId == q.UserId, ct);

                var loyaltyDto = loyaltyProfile != null ? new CustomerLoyaltySummaryDto(
                    PointsBalance: loyaltyProfile.PointsBalance,
                    LifetimePointsEarned: loyaltyProfile.LifetimePointsEarned,
                    CurrentTier: loyaltyProfile.CurrentTier,
                    TierMultiplier: Loyalty.LoyaltyEngine.GetTierMultiplier(loyaltyProfile.CurrentTier),
                    AnnualSpendMinor: loyaltyProfile.AnnualSpendMinor
                ) : null;

                // RFM Score
                var rfmScore = await db.CustomerRfmScores
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.UserId == q.UserId, ct);

                var rfmDto = rfmScore != null ? new CustomerRfmSummaryDto(
                    SegmentKey: rfmScore.SegmentKey,
                    RScore: rfmScore.RScore,
                    FScore: rfmScore.FScore,
                    MScore: rfmScore.MScore,
                    RecencyDays: rfmScore.RecencyDays,
                    CalculatedAt: rfmScore.CalculatedAt
                ) : null;

                return new Customer360Response(
                    Profile: profileDto,
                    Metrics: metricsDto,
                    Loyalty: loyaltyDto,
                    Rfm: rfmDto,
                    Tags: tags,
                    RecentOrders: recentOrders,
                    Addresses: addresses,
                    AvailableVouchers: vouchers,
                    PinnedNotes: pinnedNotes,
                    Activities: activities
                );
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/admin/customers/{userId}/360", async (
                    string userId,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var result = await mediator.Send(new Query(userId), ct);
                    return Results.Ok(ApiResponse.Success(result));
                })
                .WithTags("Admin CRM - Customer 360")
                .WithName("GetCustomer360")
                .RequireAuthorization(Permissions.Crm.ViewProfile360);
            }
        }
    }
}
