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

namespace ECommerce_API.Modules.Crm.Features.AbandonedCarts
{
    public static class ListAbandonedCarts
    {
        public sealed record Query(
            int Page = 1,
            int PageSize = 20,
            DateTime? From = null,
            DateTime? To = null,
            long? MinTotalMinor = null,
            long? MaxTotalMinor = null,
            string? CustomerName = null,
            string? CustomerEmail = null,
            string? CustomerPhone = null,
            bool? IsRecovered = null,
            string? Keyword = null,
            string? SortBy = null,
            string? SortDir = null
        ) : IRequest<PagedResponse<AbandonedCartDto>>;

        public sealed record PagedResponse<T>(
            IEnumerable<T> Items,
            int Page,
            int PageSize,
            long Total
        );

        public sealed record AbandonedCartDto(
            long CartId,
            string UserId,
            string? CustomerName,
            string? CustomerEmail,
            string? CustomerPhone,
            IEnumerable<AbandonedCartItemDto> Items,
            int TotalItemsCount,
            long TotalMinor,
            DateTime LastActivityAt,
            int RecoveryCount,
            DateTime? LastRecoverySentAt,
            bool IsRecovered
        );

        public sealed record AbandonedCartItemDto(
            long CartItemId,
            long SkuId,
            string SkuCode,
            string ProductName,
            int Quantity,
            long PriceMinor,
            long TotalMinor
        );

        internal sealed class Handler(
            IApplicationDbContext db,
            UserManager<IdentityUser> userManager
        ) : IRequestHandler<Query, PagedResponse<AbandonedCartDto>>
        {
            public async Task<PagedResponse<AbandonedCartDto>> Handle(Query q, CancellationToken ct)
            {
                // Inactivity threshold: at least 2 hours ago
                var thresholdDate = DateTime.UtcNow.AddHours(-2);

                var query = db.Carts
                    .AsNoTracking()
                    .Include(c => c.CartItems)
                    .Where(c => c.UserId != null &&
                                c.Status == (byte)CartStatus.Active &&
                                c.CartItems.Any());

                if (q.From.HasValue)
                {
                    query = query.Where(c => (c.UpdatedAt ?? c.CreatedAt) >= q.From.Value);
                }

                if (q.To.HasValue)
                {
                    var toInclusive = q.To.Value.TimeOfDay == TimeSpan.Zero
                        ? q.To.Value.Date.AddDays(1).AddTicks(-1)
                        : q.To.Value;
                    query = query.Where(c => (c.UpdatedAt ?? c.CreatedAt) <= toInclusive);
                }
                else
                {
                    // By default, carts must have been inactive for at least 2 hours
                    query = query.Where(c => (c.UpdatedAt ?? c.CreatedAt) <= thresholdDate);
                }

                // Get matching carts
                var rawCarts = await query
                    .OrderByDescending(c => c.UpdatedAt ?? c.CreatedAt)
                    .ToListAsync(ct);

                // Fetch user info for carts
                var userIds = rawCarts.Select(c => c.UserId!).Distinct().ToList();
                var userProfiles = await db.UserProfiles
                    .AsNoTracking()
                    .Where(up => userIds.Contains(up.UserId))
                    .ToDictionaryAsync(up => up.UserId, ct);

                var users = await userManager.Users
                    .AsNoTracking()
                    .Where(u => userIds.Contains(u.Id))
                    .ToDictionaryAsync(u => u.Id, ct);

                // Fetch SKUs & Product names for all cart items
                var skuIds = rawCarts.SelectMany(c => c.CartItems).Select(i => i.SkuId).Distinct().ToList();
                var skuEntities = await db.ProductSkus
                    .AsNoTracking()
                    .Include(s => s.Product)
                    .Where(s => skuIds.Contains(s.Id))
                    .ToDictionaryAsync(s => s.Id, ct);

                // Fetch recovery logs
                var cartIds = rawCarts.Select(c => c.CartId).ToList();
                var recoveryLogs = await db.CartRecoveryLogs
                    .AsNoTracking()
                    .Where(l => cartIds.Contains(l.CartId))
                    .GroupBy(l => l.CartId)
                    .Select(g => new
                    {
                        CartId = g.Key,
                        Count = g.Count(),
                        LastSentAt = g.Max(x => x.SentAt),
                        IsRecovered = g.Any(x => x.IsRecovered)
                    })
                    .ToDictionaryAsync(x => x.CartId, ct);

                // Project into DTOs
                var dtoList = new List<AbandonedCartDto>();
                foreach (var cart in rawCarts)
                {
                    users.TryGetValue(cart.UserId!, out var user);
                    userProfiles.TryGetValue(cart.UserId!, out var profile);

                    var email = user?.Email;
                    var name = profile?.FullName;
                    var phone = profile?.Phone ?? user?.PhoneNumber;

                    // Filter by keyword if provided
                    if (!string.IsNullOrWhiteSpace(q.Keyword))
                    {
                        var kw = q.Keyword.Trim().ToLowerInvariant();
                        var matches = (email != null && email.ToLowerInvariant().Contains(kw)) ||
                                      (name != null && name.ToLowerInvariant().Contains(kw)) ||
                                      (phone != null && phone.Contains(kw));
                        if (!matches) continue;
                    }

                    var items = cart.CartItems.Select(ci =>
                    {
                        skuEntities.TryGetValue(ci.SkuId, out var sku);
                        var skuCode = sku?.SkuCode ?? $"SKU-{ci.SkuId}";
                        var productName = sku?.Product?.Name ?? $"Sản phẩm #{ci.SkuId}";
                        var price = ci.PriceMinorSnapshot > 0 ? ci.PriceMinorSnapshot : (sku?.PriceMinor ?? 0);
                        return new AbandonedCartItemDto(
                            ci.CartItemId,
                            ci.SkuId,
                            skuCode,
                            productName,
                            ci.Quantity,
                            price,
                            ci.Quantity * price
                        );
                    }).ToList();

                    var totalMinor = items.Sum(i => i.TotalMinor);

                    // MinTotalMinor filter
                    if (q.MinTotalMinor.HasValue && totalMinor < q.MinTotalMinor.Value)
                    {
                        continue;
                    }

                    // MaxTotalMinor filter
                    if (q.MaxTotalMinor.HasValue && totalMinor > q.MaxTotalMinor.Value)
                    {
                        continue;
                    }

                    // CustomerName filter
                    if (!string.IsNullOrWhiteSpace(q.CustomerName) && (string.IsNullOrWhiteSpace(name) || !name.ToLower().Contains(q.CustomerName.Trim().ToLower())))
                    {
                        continue;
                    }

                    // CustomerEmail filter
                    if (!string.IsNullOrWhiteSpace(q.CustomerEmail) && (string.IsNullOrWhiteSpace(email) || !email.ToLower().Contains(q.CustomerEmail.Trim().ToLower())))
                    {
                        continue;
                    }

                    // CustomerPhone filter
                    if (!string.IsNullOrWhiteSpace(q.CustomerPhone) && (string.IsNullOrWhiteSpace(phone) || !phone.Contains(q.CustomerPhone.Trim())))
                    {
                        continue;
                    }

                    recoveryLogs.TryGetValue(cart.CartId, out var recInfo);

                    // IsRecovered filter
                    if (q.IsRecovered.HasValue)
                    {
                        var isRec = recInfo?.IsRecovered ?? false;
                        if (isRec != q.IsRecovered.Value)
                        {
                            continue;
                        }
                    }

                    dtoList.Add(new AbandonedCartDto(
                        CartId: cart.CartId,
                        UserId: cart.UserId!,
                        CustomerName: name,
                        CustomerEmail: email,
                        CustomerPhone: phone,
                        Items: items,
                        TotalItemsCount: items.Sum(i => i.Quantity),
                        TotalMinor: totalMinor,
                        LastActivityAt: cart.UpdatedAt ?? cart.CreatedAt,
                        RecoveryCount: recInfo?.Count ?? 0,
                        LastRecoverySentAt: recInfo?.LastSentAt,
                        IsRecovered: recInfo?.IsRecovered ?? false
                    ));
                }

                // Sorting
                var sortField = (q.SortBy ?? "activity").ToLowerInvariant();
                var sortDirection = (q.SortDir ?? "desc").ToLowerInvariant();

                if (sortField.EndsWith("_asc")) { sortDirection = "asc"; sortField = sortField[..^4]; }
                else if (sortField.EndsWith("_desc")) { sortDirection = "desc"; sortField = sortField[..^5]; }

                bool isAsc = sortDirection == "asc";

                dtoList = sortField switch
                {
                    "id" or "cartid" => isAsc ? dtoList.OrderBy(d => d.CartId).ToList() : dtoList.OrderByDescending(d => d.CartId).ToList(),
                    "total" or "totalminor" => isAsc ? dtoList.OrderBy(d => d.TotalMinor).ToList() : dtoList.OrderByDescending(d => d.TotalMinor).ToList(),
                    "items" or "itemcount" or "totalitemscount" => isAsc ? dtoList.OrderBy(d => d.TotalItemsCount).ToList() : dtoList.OrderByDescending(d => d.TotalItemsCount).ToList(),
                    "customer" or "customername" or "name" => isAsc ? dtoList.OrderBy(d => d.CustomerName).ToList() : dtoList.OrderByDescending(d => d.CustomerName).ToList(),
                    "email" => isAsc ? dtoList.OrderBy(d => d.CustomerEmail).ToList() : dtoList.OrderByDescending(d => d.CustomerEmail).ToList(),
                    "recovery" or "recoverycount" => isAsc ? dtoList.OrderBy(d => d.RecoveryCount).ToList() : dtoList.OrderByDescending(d => d.RecoveryCount).ToList(),
                    "isrecovered" or "recovered" or "status" => isAsc ? dtoList.OrderBy(d => d.IsRecovered).ToList() : dtoList.OrderByDescending(d => d.IsRecovered).ToList(),
                    _ => isAsc ? dtoList.OrderBy(d => d.LastActivityAt).ToList() : dtoList.OrderByDescending(d => d.LastActivityAt).ToList(),
                };

                var totalCount = dtoList.Count;
                var page = Math.Max(1, q.Page);
                var pageSize = Math.Clamp(q.PageSize, 1, 100);

                var pagedItems = dtoList
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                return new PagedResponse<AbandonedCartDto>(pagedItems, page, pageSize, totalCount);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/admin/abandoned-carts", async (
                    int? page,
                    int? pageSize,
                    int? size,
                    DateTime? from,
                    DateTime? to,
                    long? minTotalMinor,
                    long? maxTotalMinor,
                    string? customerName,
                    string? customerEmail,
                    string? customerPhone,
                    bool? isRecovered,
                    string? keyword,
                    string? sortBy,
                    string? sort,
                    string? sortDir,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var effectivePage = Math.Max(1, page ?? 1);
                    var effectiveSize = Math.Clamp(size ?? pageSize ?? 20, 1, 100);
                    var effectiveSort = sortBy ?? sort;

                    var result = await mediator.Send(new Query(
                        Page: effectivePage,
                        PageSize: effectiveSize,
                        From: from,
                        To: to,
                        MinTotalMinor: minTotalMinor,
                        MaxTotalMinor: maxTotalMinor,
                        CustomerName: customerName,
                        CustomerEmail: customerEmail,
                        CustomerPhone: customerPhone,
                        IsRecovered: isRecovered,
                        Keyword: keyword,
                        SortBy: effectiveSort,
                        SortDir: sortDir
                    ), ct);

                    return Results.Ok(ApiResponse.Success(result));
                })
                .WithTags("Admin CRM - Abandoned Carts")
                .WithName("ListAbandonedCarts")
                .RequireAuthorization(Permissions.Crm.ViewAbandonedCarts);
            }
        }
    }
}

