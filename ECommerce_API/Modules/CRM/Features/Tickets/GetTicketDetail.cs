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
    public static class GetTicketDetail
    {
        public sealed record TicketDetailDto(
            long Id,
            string TicketCode,
            string UserId,
            string? CustomerName,
            string? CustomerEmail,
            string? CustomerPhone,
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
            DateTime? ClosedAt,
            IEnumerable<TicketMessageDto> Messages,
            IEnumerable<TicketRmaDto> RmaRequests
        );

        public sealed record TicketMessageDto(
            long Id,
            string SenderType,
            string SenderId,
            string SenderName,
            string Message,
            string? AttachmentsJson,
            DateTime CreatedAt
        );

        public sealed record TicketRmaDto(
            long Id,
            long OrderId,
            long OrderItemId,
            string? ProductName,
            int Quantity,
            string Reason,
            string? ProofImagesJson,
            string ResolutionAction,
            string Status,
            long RefundAmountMinor,
            DateTime? ProcessedAt
        );

        // --- 1. ADMIN QUERY ---
        public sealed record AdminQuery(long TicketId) : IRequest<TicketDetailDto>;

        internal sealed class AdminHandler(IApplicationDbContext db) : IRequestHandler<AdminQuery, TicketDetailDto>
        {
            public async Task<TicketDetailDto> Handle(AdminQuery q, CancellationToken ct)
            {
                var ticket = await db.SupportTickets
                    .AsNoTracking()
                    .Include(t => t.Customer)
                    .Include(t => t.Messages)
                    .Include(t => t.RmaRequests)
                    .FirstOrDefaultAsync(t => t.Id == q.TicketId, ct);

                if (ticket is null)
                {
                    throw new KeyNotFoundException($"Không tìm thấy ticket #{q.TicketId}.");
                }

                // Customer Profile & Admin Profile
                var customerProfile = await db.UserProfiles
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.UserId == ticket.UserId, ct);

                string? adminName = null;
                if (!string.IsNullOrWhiteSpace(ticket.AssignedAdminId))
                {
                    var adminProfile = await db.UserProfiles
                        .AsNoTracking()
                        .FirstOrDefaultAsync(p => p.UserId == ticket.AssignedAdminId, ct);
                    adminName = adminProfile?.FullName;
                }

                var messages = ticket.Messages
                    .OrderBy(m => m.CreatedAt)
                    .Select(m => new TicketMessageDto(
                        m.Id,
                        m.SenderType,
                        m.SenderId,
                        m.SenderName,
                        m.Message,
                        m.AttachmentsJson,
                        m.CreatedAt
                    )).ToList();

                var rmaList = ticket.RmaRequests
                    .OrderBy(r => r.CreatedAt)
                    .Select(r => new TicketRmaDto(
                        r.Id,
                        r.OrderId,
                        r.OrderItemId,
                        $"Sản phẩm #{r.OrderItemId}",
                        r.Quantity,
                        r.Reason,
                        r.ProofImagesJson,
                        r.ResolutionAction,
                        r.Status,
                        r.RefundAmountMinor,
                        r.ProcessedAt
                    )).ToList();

                return new TicketDetailDto(
                    Id: ticket.Id,
                    TicketCode: ticket.TicketCode,
                    UserId: ticket.UserId,
                    CustomerName: customerProfile?.FullName ?? ticket.Customer?.FullName ?? "Khách hàng",
                    CustomerEmail: ticket.Customer?.Email,
                    CustomerPhone: customerProfile?.Phone ?? ticket.Customer?.Phone,
                    OrderId: ticket.OrderId,
                    OrderNumber: ticket.OrderNumber,
                    Subject: ticket.Subject,
                    Category: ticket.Category,
                    Priority: ticket.Priority,
                    Status: ticket.Status,
                    AssignedAdminId: ticket.AssignedAdminId,
                    AssignedAdminName: adminName,
                    CreatedAt: ticket.CreatedAt,
                    ResolvedAt: ticket.ResolvedAt,
                    ClosedAt: ticket.ClosedAt,
                    Messages: messages,
                    RmaRequests: rmaList
                );
            }
        }

        // --- 2. CUSTOMER QUERY (ME) ---
        public sealed record CustomerQuery(long TicketId, string UserId) : IRequest<TicketDetailDto>;

        internal sealed class CustomerHandler(IApplicationDbContext db) : IRequestHandler<CustomerQuery, TicketDetailDto>
        {
            public async Task<TicketDetailDto> Handle(CustomerQuery q, CancellationToken ct)
            {
                var ticket = await db.SupportTickets
                    .AsNoTracking()
                    .Include(t => t.Messages)
                    .Include(t => t.RmaRequests)
                    .FirstOrDefaultAsync(t => t.Id == q.TicketId && t.UserId == q.UserId, ct);

                if (ticket is null)
                {
                    throw new KeyNotFoundException($"Không tìm thấy ticket #{q.TicketId} của bạn.");
                }

                var messages = ticket.Messages
                    .OrderBy(m => m.CreatedAt)
                    .Select(m => new TicketMessageDto(
                        m.Id,
                        m.SenderType,
                        m.SenderId,
                        m.SenderName,
                        m.Message,
                        m.AttachmentsJson,
                        m.CreatedAt
                    )).ToList();

                var rmaList = ticket.RmaRequests
                    .OrderBy(r => r.CreatedAt)
                    .Select(r => new TicketRmaDto(
                        r.Id,
                        r.OrderId,
                        r.OrderItemId,
                        $"Sản phẩm #{r.OrderItemId}",
                        r.Quantity,
                        r.Reason,
                        r.ProofImagesJson,
                        r.ResolutionAction,
                        r.Status,
                        r.RefundAmountMinor,
                        r.ProcessedAt
                    )).ToList();

                return new TicketDetailDto(
                    Id: ticket.Id,
                    TicketCode: ticket.TicketCode,
                    UserId: ticket.UserId,
                    CustomerName: null,
                    CustomerEmail: null,
                    CustomerPhone: null,
                    OrderId: ticket.OrderId,
                    OrderNumber: ticket.OrderNumber,
                    Subject: ticket.Subject,
                    Category: ticket.Category,
                    Priority: ticket.Priority,
                    Status: ticket.Status,
                    AssignedAdminId: null,
                    AssignedAdminName: null,
                    CreatedAt: ticket.CreatedAt,
                    ResolvedAt: ticket.ResolvedAt,
                    ClosedAt: ticket.ClosedAt,
                    Messages: messages,
                    RmaRequests: rmaList
                );
            }
        }

        // --- ENDPOINTS REGISTRATION ---
        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                // Admin ticket detail
                app.MapGet("api/v1/admin/tickets/{ticketId:long}", async (
                    long ticketId,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var result = await mediator.Send(new AdminQuery(ticketId), ct);
                    return Results.Ok(ApiResponse.Success(result));
                })
                .WithTags("Admin CRM - Support Tickets")
                .WithName("GetAdminTicketDetail")
                .RequireAuthorization(Permissions.Crm.ViewTickets);

                // Customer ticket detail (Me)
                app.MapGet("api/v1/me/tickets/{ticketId:long}", async (
                    long ticketId,
                    IUserContext userContext,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var userId = userContext.UserId;
                    if (string.IsNullOrWhiteSpace(userId))
                        return Results.Unauthorized();

                    var result = await mediator.Send(new CustomerQuery(ticketId, userId), ct);
                    return Results.Ok(ApiResponse.Success(result));
                })
                .WithTags("Customer Portal - Tickets")
                .WithName("GetMyTicketDetail")
                .RequireAuthorization();
            }
        }
    }
}

