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

namespace ECommerce_API.Modules.Crm.Features.Tickets
{
    public static class ListTickets
    {
        public sealed record TicketSummaryDto(
            long Id,
            string TicketCode,
            string UserId,
            string? CustomerName,
            string? CustomerEmail,
            long? OrderId,
            string? OrderNumber,
            string Subject,
            string Category,
            string Priority,
            string Status,
            string? AssignedAdminId,
            string? AssignedAdminName,
            DateTime CreatedAt,
            DateTime? ResolvedAt,
            int MessageCount,
            bool HasRma
        );

        public sealed record PagedTicketResponse(
            IEnumerable<TicketSummaryDto> Items,
            int Page,
            int PageSize,
            long Total
        );

        // --- 1. ADMIN QUERY ---
        public sealed record ListAdminTicketsQuery(
            string? Status = null,
            string? Statuses = null,
            string? Priority = null,
            string? Category = null,
            string? AssignedAdminId = null,
            string? Keyword = null,
            string? TicketCode = null,
            string? Subject = null,
            string? OrderNumber = null,
            bool? HasRma = null,
            DateTime? CreatedFrom = null,
            DateTime? CreatedTo = null,
            DateTime? ResolvedFrom = null,
            DateTime? ResolvedTo = null,
            string? SortBy = null,
            string? SortDir = null,
            int Page = 1,
            int PageSize = 20
        ) : IRequest<PagedTicketResponse>;

        internal sealed class AdminHandler(IApplicationDbContext db) : IRequestHandler<ListAdminTicketsQuery, PagedTicketResponse>
        {
            public async Task<PagedTicketResponse> Handle(ListAdminTicketsQuery q, CancellationToken ct)
            {
                var query = db.SupportTickets
                    .AsNoTracking()
                    .Include(t => t.Customer)
                    .Include(t => t.Messages)
                    .Include(t => t.RmaRequests)
                    .AsQueryable();

                // Column Filter: TicketCode
                if (!string.IsNullOrWhiteSpace(q.TicketCode))
                {
                    var tc = q.TicketCode.Trim().ToLower();
                    query = query.Where(t => t.TicketCode.ToLower().Contains(tc));
                }

                // Column Filter: Subject
                if (!string.IsNullOrWhiteSpace(q.Subject))
                {
                    var subj = q.Subject.Trim().ToLower();
                    query = query.Where(t => t.Subject.ToLower().Contains(subj));
                }

                // Column Filter: OrderNumber
                if (!string.IsNullOrWhiteSpace(q.OrderNumber))
                {
                    var on = q.OrderNumber.Trim().ToLower();
                    query = query.Where(t => t.OrderNumber != null && t.OrderNumber.ToLower().Contains(on));
                }

                // Column Filter: Status / Statuses
                if (!string.IsNullOrWhiteSpace(q.Status))
                {
                    query = query.Where(t => t.Status.ToLower() == q.Status.Trim().ToLower());
                }
                else if (!string.IsNullOrWhiteSpace(q.Statuses))
                {
                    var sList = q.Statuses.Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => s.Trim().ToLower())
                        .ToList();
                    if (sList.Any())
                    {
                        query = query.Where(t => sList.Contains(t.Status.ToLower()));
                    }
                }

                // Column Filter: Priority
                if (!string.IsNullOrWhiteSpace(q.Priority))
                {
                    query = query.Where(t => t.Priority.ToLower() == q.Priority.Trim().ToLower());
                }

                // Column Filter: Category
                if (!string.IsNullOrWhiteSpace(q.Category))
                {
                    query = query.Where(t => t.Category.ToLower() == q.Category.Trim().ToLower());
                }

                // Column Filter: AssignedAdminId
                if (!string.IsNullOrWhiteSpace(q.AssignedAdminId))
                {
                    query = query.Where(t => t.AssignedAdminId == q.AssignedAdminId.Trim());
                }

                // Column Filter: HasRma
                if (q.HasRma.HasValue)
                {
                    query = query.Where(t => t.RmaRequests.Any() == q.HasRma.Value);
                }

                // Column Filter: CreatedAt Date Range
                if (q.CreatedFrom.HasValue)
                {
                    query = query.Where(t => t.CreatedAt >= q.CreatedFrom.Value);
                }
                if (q.CreatedTo.HasValue)
                {
                    var toDate = q.CreatedTo.Value.TimeOfDay.TotalSeconds == 0
                        ? q.CreatedTo.Value.Date.AddDays(1).AddTicks(-1)
                        : q.CreatedTo.Value;
                    query = query.Where(t => t.CreatedAt <= toDate);
                }

                // Column Filter: ResolvedAt Date Range
                if (q.ResolvedFrom.HasValue)
                {
                    query = query.Where(t => t.ResolvedAt != null && t.ResolvedAt >= q.ResolvedFrom.Value);
                }
                if (q.ResolvedTo.HasValue)
                {
                    var toDate = q.ResolvedTo.Value.TimeOfDay.TotalSeconds == 0
                        ? q.ResolvedTo.Value.Date.AddDays(1).AddTicks(-1)
                        : q.ResolvedTo.Value;
                    query = query.Where(t => t.ResolvedAt != null && t.ResolvedAt <= toDate);
                }

                // General Keyword Search
                if (!string.IsNullOrWhiteSpace(q.Keyword))
                {
                    var kw = q.Keyword.Trim().ToLower();
                    query = query.Where(t => t.TicketCode.ToLower().Contains(kw) ||
                                             t.Subject.ToLower().Contains(kw) ||
                                             (t.OrderNumber != null && t.OrderNumber.ToLower().Contains(kw)));
                }

                var total = await query.CountAsync(ct);

                var page = Math.Max(1, q.Page);
                var pageSize = Math.Clamp(q.PageSize, 1, 100);

                // Sorting
                var sortField = (q.SortBy ?? "created").ToLowerInvariant();
                var sortDirection = (q.SortDir ?? "desc").ToLowerInvariant();

                if (sortField.EndsWith("_asc")) { sortDirection = "asc"; sortField = sortField[..^4]; }
                else if (sortField.EndsWith("_desc")) { sortDirection = "desc"; sortField = sortField[..^5]; }

                bool isAsc = sortDirection == "asc";

                query = sortField switch
                {
                    "id" or "ticketid" => isAsc ? query.OrderBy(t => t.Id) : query.OrderByDescending(t => t.Id),
                    "code" or "ticketcode" => isAsc ? query.OrderBy(t => t.TicketCode) : query.OrderByDescending(t => t.TicketCode),
                    "subject" => isAsc ? query.OrderBy(t => t.Subject) : query.OrderByDescending(t => t.Subject),
                    "ordernumber" or "order" => isAsc 
                        ? query.OrderBy(t => t.OrderNumber ?? "") 
                        : query.OrderByDescending(t => t.OrderNumber ?? ""),
                    "priority" => isAsc ? query.OrderBy(t => t.Priority) : query.OrderByDescending(t => t.Priority),
                    "category" => isAsc ? query.OrderBy(t => t.Category) : query.OrderByDescending(t => t.Category),
                    "status" => isAsc ? query.OrderBy(t => t.Status) : query.OrderByDescending(t => t.Status),
                    "resolved" or "resolvedat" => isAsc ? query.OrderBy(t => t.ResolvedAt) : query.OrderByDescending(t => t.ResolvedAt),
                    _ => isAsc ? query.OrderBy(t => t.CreatedAt) : query.OrderByDescending(t => t.CreatedAt),
                };

                var ticketsRaw = await query
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync(ct);

                // Fetch customer profiles & admin profiles
                var userIds = ticketsRaw.Select(t => t.UserId).Distinct().ToList();
                var adminIds = ticketsRaw.Where(t => !string.IsNullOrWhiteSpace(t.AssignedAdminId))
                                         .Select(t => t.AssignedAdminId!)
                                         .Distinct().ToList();

                var allUserIds = userIds.Concat(adminIds).Distinct().ToList();
                var profiles = await db.UserProfiles
                    .AsNoTracking()
                    .Where(p => allUserIds.Contains(p.UserId))
                    .ToDictionaryAsync(p => p.UserId, ct);

                var dtos = ticketsRaw.Select(t =>
                {
                    profiles.TryGetValue(t.UserId, out var custProfile);
                    profiles.TryGetValue(t.AssignedAdminId ?? "", out var adminProfile);

                    return new TicketSummaryDto(
                        Id: t.Id,
                        TicketCode: t.TicketCode,
                        UserId: t.UserId,
                        CustomerName: custProfile?.FullName ?? t.Customer?.FullName ?? "Khách hàng",
                        CustomerEmail: t.Customer?.Email,
                        OrderId: t.OrderId,
                        OrderNumber: t.OrderNumber,
                        Subject: t.Subject,
                        Category: t.Category,
                        Priority: t.Priority,
                        Status: t.Status,
                        AssignedAdminId: t.AssignedAdminId,
                        AssignedAdminName: adminProfile?.FullName,
                        CreatedAt: t.CreatedAt,
                        ResolvedAt: t.ResolvedAt,
                        MessageCount: t.Messages.Count,
                        HasRma: t.RmaRequests.Any()
                    );
                });

                return new PagedTicketResponse(dtos, page, pageSize, total);
            }
        }

        // --- 2. CUSTOMER QUERY (ME) ---
        public sealed record ListMyTicketsQuery(
            string UserId,
            string? Status = null,
            int Page = 1,
            int PageSize = 10
        ) : IRequest<PagedTicketResponse>;

        internal sealed class CustomerHandler(IApplicationDbContext db) : IRequestHandler<ListMyTicketsQuery, PagedTicketResponse>
        {
            public async Task<PagedTicketResponse> Handle(ListMyTicketsQuery q, CancellationToken ct)
            {
                var query = db.SupportTickets
                    .AsNoTracking()
                    .Include(t => t.Messages)
                    .Include(t => t.RmaRequests)
                    .Where(t => t.UserId == q.UserId);

                if (!string.IsNullOrWhiteSpace(q.Status))
                {
                    query = query.Where(t => t.Status.ToLower() == q.Status.Trim().ToLower());
                }

                var total = await query.CountAsync(ct);

                var page = Math.Max(1, q.Page);
                var pageSize = Math.Clamp(q.PageSize, 1, 50);

                var ticketsRaw = await query
                    .OrderByDescending(t => t.CreatedAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync(ct);

                var dtos = ticketsRaw.Select(t => new TicketSummaryDto(
                    Id: t.Id,
                    TicketCode: t.TicketCode,
                    UserId: t.UserId,
                    CustomerName: null,
                    CustomerEmail: null,
                    OrderId: t.OrderId,
                    OrderNumber: t.OrderNumber,
                    Subject: t.Subject,
                    Category: t.Category,
                    Priority: t.Priority,
                    Status: t.Status,
                    AssignedAdminId: null,
                    AssignedAdminName: null,
                    CreatedAt: t.CreatedAt,
                    ResolvedAt: t.ResolvedAt,
                    MessageCount: t.Messages.Count,
                    HasRma: t.RmaRequests.Any()
                ));

                return new PagedTicketResponse(dtos, page, pageSize, total);
            }
        }

        // --- ENDPOINTS REGISTRATION ---
        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                // Admin tickets
                app.MapGet("api/v1/admin/tickets", async (
                    string? status,
                    string? statuses,
                    string? priority,
                    string? category,
                    string? assignedAdminId,
                    string? keyword,
                    string? ticketCode,
                    string? subject,
                    string? orderNumber,
                    bool? hasRma,
                    DateTime? createdFrom,
                    DateTime? createdTo,
                    DateTime? resolvedFrom,
                    DateTime? resolvedTo,
                    string? sortBy,
                    string? sort,
                    string? sortDir,
                    int? page,
                    int? pageSize,
                    int? size,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var effectivePage = Math.Max(1, page ?? 1);
                    var effectiveSize = Math.Clamp(size ?? pageSize ?? 20, 1, 100);
                    var effectiveSort = sortBy ?? sort;

                    var result = await mediator.Send(new ListAdminTicketsQuery(
                        Status: status,
                        Statuses: statuses,
                        Priority: priority,
                        Category: category,
                        AssignedAdminId: assignedAdminId,
                        Keyword: keyword,
                        TicketCode: ticketCode,
                        Subject: subject,
                        OrderNumber: orderNumber,
                        HasRma: hasRma,
                        CreatedFrom: createdFrom,
                        CreatedTo: createdTo,
                        ResolvedFrom: resolvedFrom,
                        ResolvedTo: resolvedTo,
                        SortBy: effectiveSort,
                        SortDir: sortDir,
                        Page: effectivePage,
                        PageSize: effectiveSize
                    ), ct);

                    return Results.Ok(ApiResponse.Success(result));
                })
                .WithTags("Admin CRM - Support Tickets")
                .WithName("ListAdminTickets")
                .RequireAuthorization(Permissions.Crm.ViewTickets);

                // Customer tickets (Me)
                app.MapGet("api/v1/me/tickets", async (
                    string? status,
                    int? page,
                    int? pageSize,
                    IUserContext userContext,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var userId = userContext.UserId;
                    if (string.IsNullOrWhiteSpace(userId))
                        return Results.Unauthorized();

                    var result = await mediator.Send(new ListMyTicketsQuery(
                        UserId: userId,
                        Status: status,
                        Page: page ?? 1,
                        PageSize: pageSize ?? 10
                    ), ct);

                    return Results.Ok(ApiResponse.Success(result));
                })
                .WithTags("Customer Portal - Tickets")
                .WithName("ListMyTickets")
                .RequireAuthorization();
            }
        }
    }
}

