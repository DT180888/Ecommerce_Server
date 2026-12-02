using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Models;
using ECommerce_API.Common.Security;
using ECommerce_Application.Common.Interfaces;
using ECommerce_Domain.Entities;
using ECommerce_Domain.Enums;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Crm.Features.AbandonedCarts
{
    public static class SendCartRecoveryEmail
    {
        public sealed record Request(string? CouponCode, string? CustomNote);

        public sealed record Command(long CartId, string? CouponCode, string? CustomNote) : IRequest<Response>;

        public sealed record Response(
            long RecoveryLogId,
            string RecipientEmail,
            string TriggerType,
            DateTime SentAt
        );

        internal sealed class Handler(
            IApplicationDbContext db,
            UserManager<IdentityUser> userManager,
            IEmailSender emailSender
        ) : IRequestHandler<Command, Response>
        {
            public async Task<Response> Handle(Command c, CancellationToken ct)
            {
                var cart = await db.Carts
                    .Include(x => x.CartItems)
                    .FirstOrDefaultAsync(x => x.CartId == c.CartId, ct);

                if (cart is null)
                {
                    throw new KeyNotFoundException($"Không tìm thấy giỏ hàng #{c.CartId}.");
                }

                if (string.IsNullOrWhiteSpace(cart.UserId))
                {
                    throw new InvalidOperationException("Giỏ hàng này thuộc về khách vãng lai (không có UserId để gửi email).");
                }

                if (!cart.CartItems.Any())
                {
                    throw new InvalidOperationException("Giỏ hàng hiện tại đang trống.");
                }

                var user = await userManager.FindByIdAsync(cart.UserId);
                if (user is null || string.IsNullOrWhiteSpace(user.Email))
                {
                    throw new InvalidOperationException("Khách hàng không có địa chỉ email hợp lệ để nhận thông báo.");
                }

                var profile = await db.UserProfiles
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.UserId == cart.UserId, ct);

                var customerName = profile?.FullName ?? user.UserName ?? "Quý khách";

                // Fetch SKUs & products in cart
                var skuIds = cart.CartItems.Select(i => i.SkuId).Distinct().ToList();
                var skuEntities = await db.ProductSkus
                    .AsNoTracking()
                    .Include(s => s.Product)
                    .Where(s => skuIds.Contains(s.Id))
                    .ToDictionaryAsync(s => s.Id, ct);

                // Build HTML email
                var emailHtml = BuildRecoveryHtmlEmail(customerName, cart.CartItems, skuEntities, c.CouponCode, c.CustomNote);

                var subject = "Bạn vẫn còn sản phẩm đang chờ trong giỏ hàng!";
                if (!string.IsNullOrWhiteSpace(c.CouponCode))
                {
                    subject = $"[Ưu đãi đặc biệt] Hoàn tất giỏ hàng ngay với mã {c.CouponCode}!";
                }

                // Send email
                await emailSender.SendEmailAsync(user.Email, subject, emailHtml);

                // Log recovery action
                var log = new CartRecoveryLog
                {
                    CartId = cart.CartId,
                    UserId = cart.UserId,
                    Channel = "Email",
                    TriggerType = "ManualAdmin",
                    CouponCodeAttached = c.CouponCode?.Trim(),
                    SentAt = DateTime.UtcNow,
                    IsRecovered = false
                };

                db.CartRecoveryLogs.Add(log);
                await db.SaveChangesAsync(ct);

                return new Response(log.Id, user.Email, log.TriggerType, log.SentAt);
            }

            private static string BuildRecoveryHtmlEmail(
                string customerName,
                IEnumerable<CartItem> items,
                Dictionary<long, ProductSku> skus,
                string? couponCode,
                string? customNote)
            {
                var sb = new StringBuilder();
                sb.Append("<div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #e2e8f0; border-radius: 8px;'>");
                sb.Append($"<h2 style='color: #1e293b;'>Xin chào {customerName},</h2>");
                sb.Append("<p style='color: #475569; font-size: 15px;'>Chúng tôi nhận thấy bạn vẫn còn các sản phẩm tuyệt vời trong giỏ hàng nhưng chưa kịp hoàn tất thanh toán.</p>");

                if (!string.IsNullOrWhiteSpace(customNote))
                {
                    sb.Append($"<div style='background-color: #f1f5f9; padding: 12px; border-left: 4px solid #3b82f6; margin: 15px 0; color: #334155;'>{customNote}</div>");
                }

                if (!string.IsNullOrWhiteSpace(couponCode))
                {
                    sb.Append("<div style='background-color: #ecfdf5; border: 1px dashed #10b981; padding: 15px; border-radius: 6px; text-align: center; margin: 20px 0;'>");
                    sb.Append("<p style='margin: 0; color: #065f46; font-size: 14px;'>Dành tặng bạn mã ưu đãi độc quyền:</p>");
                    sb.Append($"<h3 style='margin: 8px 0; color: #047857; font-size: 22px; letter-spacing: 2px;'>{couponCode}</h3>");
                    sb.Append("<p style='margin: 0; color: #065f46; font-size: 13px;'>Nhập mã tại bước thanh toán để nhận giảm giá ngay!</p>");
                    sb.Append("</div>");
                }

                sb.Append("<table style='width: 100%; border-collapse: collapse; margin-top: 20px;'>");
                sb.Append("<tr style='background-color: #f8fafc; border-bottom: 2px solid #e2e8f0;'>");
                sb.Append("<th style='padding: 10px; text-align: left; color: #475569;'>Sản phẩm</th>");
                sb.Append("<th style='padding: 10px; text-align: center; color: #475569;'>SL</th>");
                sb.Append("<th style='padding: 10px; text-align: right; color: #475569;'>Đơn giá</th>");
                sb.Append("</tr>");

                long total = 0;
                foreach (var item in items)
                {
                    skus.TryGetValue(item.SkuId, out var sku);
                    var name = sku?.Product?.Name ?? $"Sản phẩm #{item.SkuId}";
                    var price = item.PriceMinorSnapshot > 0 ? item.PriceMinorSnapshot : (sku?.PriceMinor ?? 0);
                    var lineTotal = price * item.Quantity;
                    total += lineTotal;

                    sb.Append("<tr style='border-bottom: 1px solid #f1f5f9;'>");
                    sb.Append($"<td style='padding: 10px; color: #1e293b;'>{name}</td>");
                    sb.Append($"<td style='padding: 10px; text-align: center; color: #64748b;'>{item.Quantity}</td>");
                    sb.Append($"<td style='padding: 10px; text-align: right; color: #1e293b;'>{price:N0} đ</td>");
                    sb.Append("</tr>");
                }

                sb.Append($"<tr style='font-weight: bold; background-color: #f8fafc;'><td colspan='2' style='padding: 10px; text-align: right;'>Tổng tạm tính:</td><td style='padding: 10px; text-align: right; color: #ef4444;'>{total:N0} đ</td></tr>");
                sb.Append("</table>");

                sb.Append("<div style='text-align: center; margin-top: 30px;'>");
                sb.Append("<a href='http://localhost:5173/checkout' style='background-color: #2563eb; color: #ffffff; padding: 12px 28px; text-decoration: none; border-radius: 6px; font-weight: bold; display: inline-block;'>Hoàn tất đơn hàng ngay</a>");
                sb.Append("</div>");

                sb.Append("<p style='color: #94a3b8; font-size: 12px; margin-top: 30px; text-align: center;'>Nếu bạn đã mua hàng hoặc không có nhu cầu, xin vui lòng bỏ qua email này.</p>");
                sb.Append("</div>");

                return sb.ToString();
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/admin/abandoned-carts/{cartId:long}/send-recovery", async (
                    long cartId,
                    Request req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var result = await mediator.Send(new Command(cartId, req.CouponCode, req.CustomNote), ct);
                    return Results.Ok(ApiResponse.Success(result, "Đã gửi email nhắc nhở giỏ hàng thành công."));
                })
                .WithTags("Admin CRM - Abandoned Carts")
                .WithName("SendAbandonedCartRecovery")
                .RequireAuthorization(Permissions.Crm.TriggerCartRecovery);
            }
        }
    }
}

