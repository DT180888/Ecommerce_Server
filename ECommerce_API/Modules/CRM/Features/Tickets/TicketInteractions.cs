using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Models;
using ECommerce_API.Common.Security;
using ECommerce_Application.Common.Interfaces;
using ECommerce_Domain.Entities;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Crm.Features.Tickets
{
    public static class TicketInteractions
    {
        // ==========================================
        // 1. ADD TICKET MESSAGE (ADMIN / CUSTOMER)
        // ==========================================
        public sealed record AddMessageRequest(string Message, List<string>? Attachments);

        public sealed record AddMessageCommand(
            long TicketId,
            string SenderId,
            string SenderName,
            string SenderType, // Customer or Agent
            string Message,
            List<string>? Attachments,
            string? ExpectedUserId = null // For security check when customer replies
        ) : IRequest;

        internal sealed class AddMessageHandler(IApplicationDbContext db) : IRequestHandler<AddMessageCommand>
        {
            public async Task Handle(AddMessageCommand c, CancellationToken ct)
            {
                var ticket = await db.SupportTickets.FirstOrDefaultAsync(t => t.Id == c.TicketId, ct);
                if (ticket is null)
                {
                    throw new KeyNotFoundException($"Không tìm thấy ticket #{c.TicketId}.");
                }

                if (!string.IsNullOrWhiteSpace(c.ExpectedUserId) && ticket.UserId != c.ExpectedUserId)
                {
                    throw new UnauthorizedAccessException("Bạn không có quyền gửi tin nhắn vào ticket này.");
                }

                var now = DateTime.UtcNow;

                var msg = new TicketMessage
                {
                    TicketId = c.TicketId,
                    SenderType = c.SenderType,
                    SenderId = c.SenderId,
                    SenderName = c.SenderName,
                    Message = c.Message.Trim(),
                    AttachmentsJson = c.Attachments != null && c.Attachments.Any() ? JsonSerializer.Serialize(c.Attachments) : null,
                    CreatedAt = now
                };

                db.TicketMessages.Add(msg);

                // Update ticket status on reply:
                // If Customer replied -> InProgress or Open
                // If Agent replied -> WaitingCustomer
                if (c.SenderType == "Customer" && ticket.Status != "Closed")
                {
                    ticket.Status = "InProgress";
                }
                else if (c.SenderType == "Agent" && ticket.Status != "Closed")
                {
                    ticket.Status = "WaitingCustomer";
                }

                await db.SaveChangesAsync(ct);
            }
        }

        // ==========================================
        // 2. UPDATE TICKET STATUS
        // ==========================================
        public sealed record UpdateStatusRequest(string Status);
        public sealed record UpdateStatusCommand(long TicketId, string Status) : IRequest;

        internal sealed class UpdateStatusHandler(IApplicationDbContext db) : IRequestHandler<UpdateStatusCommand>
        {
            public async Task Handle(UpdateStatusCommand c, CancellationToken ct)
            {
                var ticket = await db.SupportTickets.FirstOrDefaultAsync(t => t.Id == c.TicketId, ct);
                if (ticket is null)
                {
                    throw new KeyNotFoundException($"Không tìm thấy ticket #{c.TicketId}.");
                }

                var now = DateTime.UtcNow;
                var oldStatus = ticket.Status;
                ticket.Status = c.Status.Trim();

                if (c.Status.Equals("Resolved", StringComparison.OrdinalIgnoreCase))
                {
                    ticket.ResolvedAt = now;
                }
                else if (c.Status.Equals("Closed", StringComparison.OrdinalIgnoreCase))
                {
                    ticket.ClosedAt = now;
                    if (!ticket.ResolvedAt.HasValue) ticket.ResolvedAt = now;
                }

                await db.SaveChangesAsync(ct);
            }
        }

        // ==========================================
        // 3. ASSIGN TICKET TO ADMIN
        // ==========================================
        public sealed record AssignTicketRequest(string AssignedAdminId);
        public sealed record AssignTicketCommand(long TicketId, string AssignedAdminId) : IRequest;

        internal sealed class AssignTicketHandler(IApplicationDbContext db) : IRequestHandler<AssignTicketCommand>
        {
            public async Task Handle(AssignTicketCommand c, CancellationToken ct)
            {
                var ticket = await db.SupportTickets.FirstOrDefaultAsync(t => t.Id == c.TicketId, ct);
                if (ticket is null)
                {
                    throw new KeyNotFoundException($"Không tìm thấy ticket #{c.TicketId}.");
                }

                ticket.AssignedAdminId = c.AssignedAdminId.Trim();
                if (ticket.Status == "Open")
                {
                    ticket.Status = "InProgress";
                }

                await db.SaveChangesAsync(ct);
            }
        }

        // ==========================================
        // 4. APPROVE RMA REFUND / ACTION
        // ==========================================
        public sealed record ApproveRmaRequest(
            long RmaId,
            string Status, // Approved, Refunded, Rejected
            long? RefundAmountMinor,
            string? Note
        );

        public sealed record ApproveRmaCommand(
            long TicketId,
            long RmaId,
            string Status,
            long? RefundAmountMinor,
            string? Note,
            string AdminId
        ) : IRequest;

        internal sealed class ApproveRmaHandler(IApplicationDbContext db) : IRequestHandler<ApproveRmaCommand>
        {
            public async Task Handle(ApproveRmaCommand c, CancellationToken ct)
            {
                var rma = await db.RmaRequests
                    .Include(r => r.Ticket)
                    .FirstOrDefaultAsync(r => r.Id == c.RmaId && r.TicketId == c.TicketId, ct);

                if (rma is null)
                {
                    throw new KeyNotFoundException($"Không tìm thấy yêu cầu RMA #{c.RmaId} trong ticket #{c.TicketId}.");
                }

                var now = DateTime.UtcNow;
                rma.Status = c.Status.Trim();
                rma.ApprovedByAdminId = c.AdminId;
                rma.ProcessedAt = now;

                if (c.RefundAmountMinor.HasValue && c.RefundAmountMinor.Value > 0)
                {
                    rma.RefundAmountMinor = c.RefundAmountMinor.Value;
                }

                // If approved or refunded: deduct proportionate loyalty points if customer has profile
                if (rma.Status.Equals("Refunded", StringComparison.OrdinalIgnoreCase) ||
                    rma.Status.Equals("Approved", StringComparison.OrdinalIgnoreCase))
                {
                    var loyaltyProfile = await db.UserLoyaltyProfiles
                        .FirstOrDefaultAsync(lp => lp.UserId == rma.Ticket.UserId, ct);

                    if (loyaltyProfile != null && rma.RefundAmountMinor > 0)
                    {
                        var pointsToDeduct = (int)Math.Floor(rma.RefundAmountMinor / 10000.0);
                        if (pointsToDeduct > 0)
                        {
                            loyaltyProfile.PointsBalance = Math.Max(0, loyaltyProfile.PointsBalance - pointsToDeduct);
                            loyaltyProfile.UpdatedAt = now;

                            var ledger = new LoyaltyPointLedger
                            {
                                UserId = rma.Ticket.UserId,
                                OrderId = rma.OrderId,
                                PointsDelta = -pointsToDeduct,
                                BalanceAfter = loyaltyProfile.PointsBalance,
                                SourceType = "OrderRefundDeduct",
                                Description = $"Khấu trừ điểm thưởng do duyệt hoàn trả RMA #{rma.Id} đơn #{rma.OrderId}",
                                CreatedByAdminId = c.AdminId,
                                CreatedAt = now
                            };

                            db.LoyaltyPointLedgers.Add(ledger);
                        }
                    }
                }

                // Log message to ticket thread
                var adminProfile = await db.UserProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == c.AdminId, ct);
                var adminName = adminProfile?.FullName ?? "Quản trị viên";

                var actionNote = $"[RMA CẬP NHẬT] Yêu cầu đổi trả #{rma.Id} đã được chuyển sang trạng thái '{rma.Status}'. Số tiền duyệt: {rma.RefundAmountMinor:N0} đ. {(string.IsNullOrWhiteSpace(c.Note) ? "" : "Ghi chú: " + c.Note)}";

                db.TicketMessages.Add(new TicketMessage
                {
                    TicketId = c.TicketId,
                    SenderType = "System",
                    SenderId = c.AdminId,
                    SenderName = adminName,
                    Message = actionNote,
                    CreatedAt = now
                });

                await db.SaveChangesAsync(ct);
            }
        }

        // ==========================================
        // ENDPOINT REGISTRATIONS
        // ==========================================
        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                // Admin interactions
                var adminGroup = app.MapGroup("api/v1/admin/tickets/{ticketId:long}")
                    .WithTags("Admin CRM - Support Tickets");

                // Admin post message
                adminGroup.MapPost("messages", async (
                    long ticketId,
                    AddMessageRequest req,
                    IUserContext userContext,
                    IApplicationDbContext db,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var adminId = userContext.UserId ?? "Admin";
                    var profile = await db.UserProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == adminId, ct);
                    var adminName = profile?.FullName ?? userContext.Email ?? "Nhân viên CSKH";

                    await mediator.Send(new AddMessageCommand(
                        TicketId: ticketId,
                        SenderId: adminId,
                        SenderName: adminName,
                        SenderType: "Agent",
                        Message: req.Message,
                        Attachments: req.Attachments
                    ), ct);

                    return Results.Ok(ApiResponse.Success("Đã gửi phản hồi."));
                })
                .WithName("AdminReplyTicket")
                .RequireAuthorization(Permissions.Crm.ManageTickets);

                // Admin update status
                adminGroup.MapPatch("status", async (
                    long ticketId,
                    UpdateStatusRequest req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    await mediator.Send(new UpdateStatusCommand(ticketId, req.Status), ct);
                    return Results.Ok(ApiResponse.Success("Đã cập nhật trạng thái ticket."));
                })
                .WithName("AdminUpdateTicketStatus")
                .RequireAuthorization(Permissions.Crm.ManageTickets);

                // Admin assign
                adminGroup.MapPost("assign", async (
                    long ticketId,
                    AssignTicketRequest req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    await mediator.Send(new AssignTicketCommand(ticketId, req.AssignedAdminId), ct);
                    return Results.Ok(ApiResponse.Success("Đã phân công nhân viên phụ trách ticket."));
                })
                .WithName("AdminAssignTicket")
                .RequireAuthorization(Permissions.Crm.ManageTickets);

                // Admin approve RMA
                adminGroup.MapPost("rma/approve-refund", async (
                    long ticketId,
                    ApproveRmaRequest req,
                    IUserContext userContext,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var adminId = userContext.UserId ?? "Admin";
                    await mediator.Send(new ApproveRmaCommand(
                        TicketId: ticketId,
                        RmaId: req.RmaId,
                        Status: req.Status,
                        RefundAmountMinor: req.RefundAmountMinor,
                        Note: req.Note,
                        AdminId: adminId
                    ), ct);

                    return Results.Ok(ApiResponse.Success("Đã xử lý yêu cầu RMA thành công."));
                })
                .WithName("AdminApproveRmaRefund")
                .RequireAuthorization(Permissions.Crm.ApproveRma);

                // Customer interactions (Me)
                app.MapPost("api/v1/me/tickets/{ticketId:long}/messages", async (
                    long ticketId,
                    AddMessageRequest req,
                    IUserContext userContext,
                    IApplicationDbContext db,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var userId = userContext.UserId;
                    if (string.IsNullOrWhiteSpace(userId))
                        return Results.Unauthorized();

                    var profile = await db.UserProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId, ct);
                    var customerName = profile?.FullName ?? userContext.Email ?? "Khách hàng";

                    await mediator.Send(new AddMessageCommand(
                        TicketId: ticketId,
                        SenderId: userId,
                        SenderName: customerName,
                        SenderType: "Customer",
                        Message: req.Message,
                        Attachments: req.Attachments,
                        ExpectedUserId: userId
                    ), ct);

                    return Results.Ok(ApiResponse.Success("Đã gửi phản hồi thành công."));
                })
                .WithTags("Customer Portal - Tickets")
                .WithName("CustomerReplyTicket")
                .RequireAuthorization();
            }
        }
    }
}

