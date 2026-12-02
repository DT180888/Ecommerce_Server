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
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Crm.Features.Rfm
{
    public static class GetRfmSegments
    {
        public sealed record SegmentSummaryDto(
            string Key,
            string Name,
            string ColorHex,
            string Description,
            int CustomerCount,
            double Percentage,
            long AverageSpendMinor,
            double AverageOrders
        );

        public sealed record SegmentUserDto(
            string UserId,
            string? FullName,
            string? Email,
            string? Phone,
            int RScore,
            int FScore,
            int MScore,
            int RecencyDays,
            int OrderCount,
            long TotalSpendMinor,
            DateTime LastOrderDate
        );

        public sealed record PagedSegmentUsersResponse(
            IEnumerable<SegmentUserDto> Items,
            int Page,
            int PageSize,
            long Total
        );

        // --- 1. OVERVIEW STATS QUERY ---
        public sealed record OverviewQuery : IRequest<IEnumerable<SegmentSummaryDto>>;

        internal sealed class OverviewHandler(IApplicationDbContext db) : IRequestHandler<OverviewQuery, IEnumerable<SegmentSummaryDto>>
        {
            public async Task<IEnumerable<SegmentSummaryDto>> Handle(OverviewQuery q, CancellationToken ct)
            {
                var allScores = await db.CustomerRfmScores.AsNoTracking().ToListAsync(ct);
                var totalUsers = allScores.Count;

                var segmentDefinitions = new (string Key, string Name, string Color, string Desc)[]
                {
                    ("Champions", "Khách hàng VIP / Quán quân", "#10B981", "Mua gần đây nhất, thường xuyên nhất và chi tiêu nhiều nhất."),
                    ("Loyal", "Khách hàng Trung thành", "#3B82F6", "Mua sắm đều đặn, phản hồi tốt với các chương trình khuyến mãi."),
                    ("Potential", "Khách hàng Tiềm năng", "#8B5CF6", "Chi tiêu khá, mới mua gần đây, cần thêm ưu đãi để thành khách quen."),
                    ("NewCustomers", "Khách hàng Mới", "#06B6D4", "Mới mua đơn đầu tiên gần đây, cần chăm sóc chu đáo."),
                    ("Promising", "Khách hàng Đầy hứa hẹn", "#F59E0B", "Đã mua sắm gần đây nhưng số tiền còn khiêm tốn."),
                    ("AtRisk", "Có nguy cơ rời bỏ", "#F97316", "Từng mua thường xuyên nhưng lâu rồi chưa quay lại."),
                    ("Hibernating", "Khách hàng Ngủ đông", "#EC4899", "Đơn mua cuối cách đây rất lâu, chi tiêu và tần suất thấp."),
                    ("Lost", "Khách hàng Đã mất", "#64748B", "Điểm R, F thấp nhất, cần chiến dịch tái kích hoạt mạnh.")
                };

                var result = new List<SegmentSummaryDto>();

                foreach (var def in segmentDefinitions)
                {
                    var segUsers = allScores.Where(s => s.SegmentKey.Equals(def.Key, StringComparison.OrdinalIgnoreCase)).ToList();
                    var count = segUsers.Count;
                    var pct = totalUsers > 0 ? Math.Round((double)count / totalUsers * 100.0, 1) : 0;
                    var avgSpend = count > 0 ? (long)segUsers.Average(s => s.TotalSpendMinor) : 0;
                    var avgOrders = count > 0 ? Math.Round(segUsers.Average(s => s.OrderCount), 1) : 0;

                    result.Add(new SegmentSummaryDto(
                        Key: def.Key,
                        Name: def.Name,
                        ColorHex: def.Color,
                        Description: def.Desc,
                        CustomerCount: count,
                        Percentage: pct,
                        AverageSpendMinor: avgSpend,
                        AverageOrders: avgOrders
                    ));
                }

                return result;
            }
        }

        // --- 2. USERS IN SEGMENT QUERY ---
        public sealed record SegmentUsersQuery(
            string SegmentKey,
            string? Keyword = null,
            int Page = 1,
            int PageSize = 20
        ) : IRequest<PagedSegmentUsersResponse>;

        internal sealed class SegmentUsersHandler(IApplicationDbContext db) : IRequestHandler<SegmentUsersQuery, PagedSegmentUsersResponse>
        {
            public async Task<PagedSegmentUsersResponse> Handle(SegmentUsersQuery q, CancellationToken ct)
            {
                var query = db.CustomerRfmScores
                    .AsNoTracking()
                    .Where(s => s.SegmentKey.ToLower() == q.SegmentKey.Trim().ToLower());

                if (!string.IsNullOrWhiteSpace(q.Keyword))
                {
                    var kw = q.Keyword.Trim().ToLower();
                    var matchingProfileIds = db.UserProfiles
                        .AsNoTracking()
                        .Where(p =>
                            (p.FullName != null && p.FullName.ToLower().Contains(kw)) ||
                            (p.Phone != null && p.Phone.ToLower().Contains(kw)))
                        .Select(p => p.UserId);
                    var matchingOrderUserIds = db.Orders
                        .AsNoTracking()
                        .Where(o => o.UserId != null && o.Email != null && o.Email.ToLower().Contains(kw))
                        .Select(o => o.UserId!);

                    query = query.Where(s =>
                        s.UserId.ToLower().Contains(kw) ||
                        matchingProfileIds.Contains(s.UserId) ||
                        matchingOrderUserIds.Contains(s.UserId));
                }

                var total = await query.CountAsync(ct);

                var page = Math.Max(1, q.Page);
                var pageSize = Math.Clamp(q.PageSize, 1, 100);

                var scores = await query
                    .OrderByDescending(s => s.TotalSpendMinor)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync(ct);

                var userIds = scores.Select(s => s.UserId).ToList();
                var profiles = await db.UserProfiles
                    .AsNoTracking()
                    .Where(p => userIds.Contains(p.UserId))
                    .ToDictionaryAsync(p => p.UserId, ct);

                // Fetch emails from Orders or Users
                var userEmails = await db.Orders
                    .AsNoTracking()
                    .Where(o => userIds.Contains(o.UserId!) && o.Email != null)
                    .GroupBy(o => o.UserId!)
                    .Select(g => new { UserId = g.Key, Email = g.First().Email })
                    .ToDictionaryAsync(x => x.UserId, x => x.Email, ct);

                var items = scores.Select(s =>
                {
                    profiles.TryGetValue(s.UserId, out var p);
                    userEmails.TryGetValue(s.UserId, out var email);

                    return new SegmentUserDto(
                        UserId: s.UserId,
                        FullName: p?.FullName ?? "Khách hàng",
                        Email: email,
                        Phone: p?.Phone,
                        RScore: s.RScore,
                        FScore: s.FScore,
                        MScore: s.MScore,
                        RecencyDays: s.RecencyDays,
                        OrderCount: s.OrderCount,
                        TotalSpendMinor: s.TotalSpendMinor,
                        LastOrderDate: s.LastOrderDate
                    );
                });

                return new PagedSegmentUsersResponse(items, page, pageSize, total);
            }
        }

        // --- ENDPOINTS REGISTRATION ---
        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                var group = app.MapGroup("api/v1/admin/customers/segments")
                    .WithTags("Admin CRM - RFM Segmentation")
                    .RequireAuthorization(Permissions.Crm.ManageSegments);

                // 1. Overview stats
                group.MapGet("", async (ISender mediator, CancellationToken ct) =>
                {
                    var result = await mediator.Send(new OverviewQuery(), ct);
                    return Results.Ok(ApiResponse.Success(result));
                })
                .WithName("GetRfmSegmentsOverview");

                // 2. Users in segment
                group.MapGet("{segmentKey}/users", async (
                    string segmentKey,
                    string? keyword,
                    int? page,
                    int? pageSize,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var result = await mediator.Send(new SegmentUsersQuery(
                        SegmentKey: segmentKey,
                        Keyword: keyword,
                        Page: page ?? 1,
                        PageSize: pageSize ?? 20
                    ), ct);

                    return Results.Ok(ApiResponse.Success(result));
                })
                .WithName("GetRfmSegmentUsers");

                // 3. Trigger recalculate now
                group.MapPost("calculate-now", async (
                    IApplicationDbContext db,
                    CancellationToken ct) =>
                {
                    var processedCount = await RfmCalculationEngine.RecalculateAllAsync(db, ct);
                    return Results.Ok(ApiResponse.Success($"Đã tính toán phân cụm RFM thành công cho {processedCount} khách hàng."));
                })
                .WithName("RecalculateRfmNow");

                // 4. Export audience CSV
                group.MapGet("{segmentKey}/export", async (
                    string segmentKey,
                    IApplicationDbContext db,
                    CancellationToken ct) =>
                {
                    var scores = await db.CustomerRfmScores
                        .AsNoTracking()
                        .Where(s => s.SegmentKey.ToLower() == segmentKey.Trim().ToLower())
                        .OrderByDescending(s => s.TotalSpendMinor)
                        .ToListAsync(ct);

                    var userIds = scores.Select(s => s.UserId).ToList();
                    var profiles = await db.UserProfiles
                        .AsNoTracking()
                        .Where(p => userIds.Contains(p.UserId))
                        .ToDictionaryAsync(p => p.UserId, ct);

                    var userEmails = await db.Orders
                        .AsNoTracking()
                        .Where(o => userIds.Contains(o.UserId!) && o.Email != null)
                        .GroupBy(o => o.UserId!)
                        .Select(g => new { UserId = g.Key, Email = g.First().Email })
                        .ToDictionaryAsync(x => x.UserId, x => x.Email, ct);

                    var sb = new StringBuilder();
                    sb.Append('\uFEFF'); // UTF-8 BOM
                    sb.AppendLine("Mã Khách Hàng,Họ và Tên,Email,Số Điện Thoại,R-Score,F-Score,M-Score,Số Ngày Chưa Mua,Tổng Đơn (12T),Tổng Chi Tiêu (VND),Ngày Mua Cuối");

                    foreach (var s in scores)
                    {
                        profiles.TryGetValue(s.UserId, out var p);
                        userEmails.TryGetValue(s.UserId, out var email);

                        var name = (p?.FullName ?? "Khách hàng").Replace(",", " ");
                        var phone = p?.Phone ?? "";
                        var em = email ?? "";
                        var lastDate = s.LastOrderDate.ToString("yyyy-MM-dd HH:mm");

                        sb.AppendLine($"{s.UserId},{name},{em},{phone},{s.RScore},{s.FScore},{s.MScore},{s.RecencyDays},{s.OrderCount},{s.TotalSpendMinor},{lastDate}");
                    }

                    var bytes = Encoding.UTF8.GetBytes(sb.ToString());
                    var filename = $"audience-{segmentKey.ToLowerInvariant()}-{DateTime.UtcNow:yyyyMMddHHmm}.csv";
                    return Results.File(bytes, "text/csv; charset=utf-8", filename);
                })
                .WithName("ExportRfmAudienceCsv");
            }
        }
    }
}

