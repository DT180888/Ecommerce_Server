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
    public static class CreateTicket
    {
        public sealed record CreateTicketRequest(
            string? UserId, // Required for Admin
            long? OrderId,
            string Subject,
            string Category, // OrderIssue, DefectiveItem, ReturnRefund, GeneralInquiry
            string? Priority, // Low, Normal, High, Urgent
            string Message,
            List<string>? Attachments,
            CreateRmaItemRequest? RmaItem
        );

        public sealed record CreateRmaItemRequest(
            long OrderItemId,
            int Quantity,
            string Reason,
            List<string>? ProofImages,
            string? ResolutionAction // Refund, ExchangeNew, StoreCredit
        );

        public sealed record CreateTicketResponse(
            long TicketId,
            string TicketCode,
            string Status,
            DateTime CreatedAt
        );

        public sealed record Command(
            string UserId,
            string CreatorId,
            string CreatorName,
            string SenderType, // Customer or Agent
            long? OrderId,
            string Subject,
            string Category,
            string Priority,
            string Message,
            List<string>? Attachments,
            CreateRmaItemRequest? RmaItem
        ) : IRequest<CreateTicketResponse>;

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.UserId).NotEmpty();
                RuleFor(x => x.Subject).NotEmpty().MaximumLength(255);
                RuleFor(x => x.Message).NotEmpty();
                RuleFor(x => x.Category).NotEmpty().MaximumLength(50);
            }
        }

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command, CreateTicketResponse>
        {
            public async Task<CreateTicketResponse> Handle(Command c, CancellationToken ct)
            {
                // Generate Ticket Code: TK-yyyyMM-XXXX
                var monthStr = DateTime.UtcNow.ToString("yyyyMM");
                var randomSuffix = Random.Shared.Next(1000, 9999);
                var ticketCode = $"TK-{monthStr}-{randomSuffix}";

                // Ensure unique code
                while (await db.SupportTickets.AnyAsync(t => t.TicketCode == ticketCode, ct))
                {
                    randomSuffix = Random.Shared.Next(1000, 9999);
                    ticketCode = $"TK-{monthStr}-{randomSuffix}";
                }

                var now = DateTime.UtcNow;

                string? orderNumber = null;
                long? customerId = null;
                if (c.OrderId.HasValue && c.OrderId.Value > 0)
                {
                    var orderInfo = await db.Orders.AsNoTracking()
                        .Where(o => o.OrderId == c.OrderId.Value)
                        .Select(o => new { o.OrderNumber, o.CustomerId, o.UserId })
                        .FirstOrDefaultAsync(ct);

                    if (orderInfo == null)
                        throw new InvalidOperationException("Không tìm thấy đơn hàng liên quan.");

                    if (string.Equals(c.SenderType, "Customer", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(orderInfo.UserId, c.UserId, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new UnauthorizedAccessException("Bạn không có quyền tạo yêu cầu cho đơn hàng này.");
                    }

                    orderNumber = orderInfo.OrderNumber;
                    customerId = orderInfo.CustomerId;
                }

                if (!customerId.HasValue && !string.IsNullOrWhiteSpace(c.UserId))
                {
                    customerId = await db.Customers.AsNoTracking()
                        .Where(cu => cu.UserId == c.UserId)
                        .Select(cu => (long?)cu.CustomerId)
                        .FirstOrDefaultAsync(ct);
                }

                var ticket = new SupportTicket
                {
                    TicketCode = ticketCode,
                    UserId = c.UserId,
                    CustomerId = customerId,
                    OrderId = c.OrderId,
                    OrderNumber = orderNumber,
                    Subject = c.Subject.Trim(),
                    Category = c.Category.Trim(),
                    Priority = string.IsNullOrWhiteSpace(c.Priority) ? "Normal" : c.Priority.Trim(),
                    Status = "Open",
                    CreatedAt = now
                };

                db.SupportTickets.Add(ticket);

                // Initial message
                var initialMsg = new TicketMessage
                {
                    Ticket = ticket,
                    SenderType = c.SenderType,
                    SenderId = c.CreatorId,
                    SenderName = c.CreatorName,
                    Message = c.Message.Trim(),
                    AttachmentsJson = c.Attachments != null && c.Attachments.Any() ? JsonSerializer.Serialize(c.Attachments) : null,
                    CreatedAt = now
                };

                db.TicketMessages.Add(initialMsg);

                // Optional RMA Request
                if (c.RmaItem != null)
                {
                    if (!c.OrderId.HasValue || c.OrderId.Value <= 0)
                        throw new InvalidOperationException("Yêu cầu đổi trả (RMA) bắt buộc phải chọn đơn hàng.");

                    var orderItem = await db.OrderItems
                        .AsNoTracking()
                        .FirstOrDefaultAsync(oi => oi.OrderItemId == c.RmaItem.OrderItemId && oi.OrderId == c.OrderId.Value, ct);

                    if (orderItem == null)
                        throw new InvalidOperationException("Không tìm thấy sản phẩm tương ứng trong đơn hàng để tạo yêu cầu đổi trả (RMA).");

                    var refundEstMinor = (orderItem.LineTotalMinor.HasValue && orderItem.Qty > 0)
                        ? (orderItem.LineTotalMinor.Value / orderItem.Qty) * Math.Min(c.RmaItem.Quantity, orderItem.Qty)
                        : orderItem.UnitPriceMinor * Math.Min(c.RmaItem.Quantity, orderItem.Qty);

                    var rma = new RmaRequest
                    {
                        Ticket = ticket,
                        OrderId = c.OrderId.Value,
                        OrderItemId = c.RmaItem.OrderItemId,
                        Quantity = Math.Max(1, Math.Min(c.RmaItem.Quantity, orderItem.Qty)),
                        Reason = c.RmaItem.Reason.Trim(),
                        ProofImagesJson = c.RmaItem.ProofImages != null && c.RmaItem.ProofImages.Any() ? JsonSerializer.Serialize(c.RmaItem.ProofImages) : null,
                        ResolutionAction = string.IsNullOrWhiteSpace(c.RmaItem.ResolutionAction) ? "Refund" : c.RmaItem.ResolutionAction.Trim(),
                        Status = "PendingApproval",
                        RefundAmountMinor = refundEstMinor,
                        CreatedAt = now
                    };

                    db.RmaRequests.Add(rma);
                }

                await db.SaveChangesAsync(ct);

                return new CreateTicketResponse(ticket.Id, ticket.TicketCode, ticket.Status, ticket.CreatedAt);
            }
        }

        // --- ENDPOINTS REGISTRATION ---
        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                // Admin creates ticket on behalf of user
                app.MapPost("api/v1/admin/tickets", async (
                    CreateTicketRequest req,
                    IUserContext userContext,
                    IApplicationDbContext db,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    if (string.IsNullOrWhiteSpace(req.UserId))
                        return Results.BadRequest(ApiResponse.Fail("UserId là bắt buộc khi Admin tạo ticket."));

                    var adminId = userContext.UserId ?? "Admin";
                    var adminProfile = await db.UserProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == adminId, ct);
                    var adminName = adminProfile?.FullName ?? userContext.Email ?? "Nhân viên CSKH";

                    var cmd = new Command(
                        UserId: req.UserId,
                        CreatorId: adminId,
                        CreatorName: adminName,
                        SenderType: "Agent",
                        OrderId: req.OrderId,
                        Subject: req.Subject,
                        Category: req.Category,
                        Priority: req.Priority ?? "Normal",
                        Message: req.Message,
                        Attachments: req.Attachments,
                        RmaItem: req.RmaItem
                    );

                    var result = await mediator.Send(cmd, ct);
                    return Results.Ok(ApiResponse.Success(result, "Tạo ticket thành công."));
                })
                .WithTags("Admin CRM - Support Tickets")
                .WithName("AdminCreateTicket")
                .RequireAuthorization(Permissions.Crm.ManageTickets);

                // Customer submits ticket
                app.MapPost("api/v1/me/tickets", async (
                    CreateTicketRequest req,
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

                    var cmd = new Command(
                        UserId: userId,
                        CreatorId: userId,
                        CreatorName: customerName,
                        SenderType: "Customer",
                        OrderId: req.OrderId,
                        Subject: req.Subject,
                        Category: req.Category,
                        Priority: "Normal",
                        Message: req.Message,
                        Attachments: req.Attachments,
                        RmaItem: req.RmaItem
                    );

                    var result = await mediator.Send(cmd, ct);
                    return Results.Ok(ApiResponse.Success(result, "Gửi phiếu yêu cầu hỗ trợ thành công."));
                })
                .WithTags("Customer Portal - Tickets")
                .WithName("CustomerCreateTicket")
                .RequireAuthorization();
            }
        }
    }
}
