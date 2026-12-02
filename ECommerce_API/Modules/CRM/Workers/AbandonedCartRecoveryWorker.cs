using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ECommerce_Application.Common.Interfaces;
using ECommerce_Domain.Entities;
using ECommerce_Domain.Enums;

namespace ECommerce_API.Modules.Crm.Workers
{
    public class AbandonedCartRecoveryWorker : BackgroundService
    {
        private readonly ILogger<AbandonedCartRecoveryWorker> _logger;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(30);

        public AbandonedCartRecoveryWorker(
            ILogger<AbandonedCartRecoveryWorker> logger,
            IServiceScopeFactory scopeFactory)
        {
            _logger = logger;
            _scopeFactory = scopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("AbandonedCartRecoveryWorker is starting.");

            // Initial delay of 2 minutes to let the app fully initialize
            try
            {
                await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
                    var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSender>();

                    await ProcessAbandonedCartsAsync(db, emailSender, stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Error occurred in AbandonedCartRecoveryWorker.");
                }

                try
                {
                    await Task.Delay(_checkInterval, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }

            _logger.LogInformation("AbandonedCartRecoveryWorker has stopped.");
        }

        private async Task ProcessAbandonedCartsAsync(
            IApplicationDbContext db,
            IEmailSender emailSender,
            CancellationToken ct)
        {
            var now = DateTime.UtcNow;
            var twoHoursAgo = now.AddHours(-2);
            var sevenDaysAgo = now.AddDays(-7);

            // Find carts inactive between 2 hours and 7 days
            var abandonedCarts = await db.Carts
                .Include(c => c.CartItems)
                .Where(c => c.UserId != null &&
                            c.Status == (byte)CartStatus.Active &&
                            c.CartItems.Any() &&
                            (c.UpdatedAt ?? c.CreatedAt) <= twoHoursAgo &&
                            (c.UpdatedAt ?? c.CreatedAt) >= sevenDaysAgo)
                .ToListAsync(ct);

            if (!abandonedCarts.Any()) return;

            var cartIds = abandonedCarts.Select(c => c.CartId).ToList();
            var recoveryLogs = await db.CartRecoveryLogs
                .Where(l => cartIds.Contains(l.CartId))
                .ToListAsync(ct);

            var userIds = abandonedCarts.Select(c => c.UserId!).Distinct().ToList();
            var userProfiles = await db.UserProfiles
                .AsNoTracking()
                .Where(p => userIds.Contains(p.UserId))
                .ToDictionaryAsync(p => p.UserId, ct);

            // Also fetch emails from orders
            var userEmails = await db.Orders
                .AsNoTracking()
                .Where(o => userIds.Contains(o.UserId!) && o.Email != null)
                .GroupBy(o => o.UserId!)
                .Select(g => new { UserId = g.Key, Email = g.First().Email })
                .ToDictionaryAsync(x => x.UserId, x => x.Email, ct);

            var skuIds = abandonedCarts.SelectMany(c => c.CartItems).Select(i => i.SkuId).Distinct().ToList();
            var skus = await db.ProductSkus
                .AsNoTracking()
                .Include(s => s.Product)
                .Where(s => skuIds.Contains(s.Id))
                .ToDictionaryAsync(s => s.Id, ct);

            foreach (var cart in abandonedCarts)
            {
                var logsForCart = recoveryLogs.Where(l => l.CartId == cart.CartId).ToList();

                // If customer already recovered (bought), skip
                if (logsForCart.Any(l => l.IsRecovered)) continue;

                var lastLog = logsForCart.OrderByDescending(l => l.SentAt).FirstOrDefault();
                var cartAgeHours = (now - (cart.UpdatedAt ?? cart.CreatedAt)).TotalHours;

                string? triggerToSend = null;
                string? couponCode = null;

                if (lastLog == null && cartAgeHours >= 2)
                {
                    // Milestone 1: 2 hours reached, send first gentle reminder
                    triggerToSend = "Auto_2h";
                }
                else if (lastLog != null && lastLog.TriggerType == "Auto_2h" && cartAgeHours >= 24 &&
                         (now - lastLog.SentAt).TotalHours >= 20 && !logsForCart.Any(l => l.TriggerType == "Auto_24h"))
                {
                    // Milestone 2: 24 hours reached, send second reminder with discount coupon
                    triggerToSend = "Auto_24h";
                    couponCode = "RECOVER5";
                }

                if (triggerToSend != null)
                {
                    userEmails.TryGetValue(cart.UserId!, out var email);
                    userProfiles.TryGetValue(cart.UserId!, out var profile);

                    if (string.IsNullOrWhiteSpace(email)) continue;

                    var customerName = profile?.FullName ?? "Quý khách";
                    var subject = triggerToSend == "Auto_2h"
                        ? "Bạn vẫn còn sản phẩm đang chờ trong giỏ hàng!"
                        : "[Ưu đãi độc quyền 5%] Đừng bỏ lỡ giỏ hàng của bạn!";

                    var html = BuildCartHtml(customerName, cart.CartItems, skus, couponCode);

                    try
                    {
                        await emailSender.SendEmailAsync(email, subject, html);

                        var newLog = new CartRecoveryLog
                        {
                            CartId = cart.CartId,
                            UserId = cart.UserId!,
                            Channel = "Email",
                            TriggerType = triggerToSend,
                            CouponCodeAttached = couponCode,
                            SentAt = now,
                            IsRecovered = false
                        };

                        db.CartRecoveryLogs.Add(newLog);
                        await db.SaveChangesAsync(ct);
                        _logger.LogInformation("Sent {Trigger} recovery email for cart #{CartId} to {Email}", triggerToSend, cart.CartId, email);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to send recovery email for cart #{CartId}", cart.CartId);
                    }
                }
            }
        }

        private static string BuildCartHtml(
            string customerName,
            IEnumerable<CartItem> items,
            Dictionary<long, ProductSku> skus,
            string? couponCode)
        {
            var sb = new StringBuilder();
            sb.Append("<div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #e2e8f0; border-radius: 8px;'>");
            sb.Append($"<h2 style='color: #1e293b;'>Xin chào {customerName},</h2>");
            sb.Append("<p style='color: #475569; font-size: 15px;'>Các sản phẩm bạn yêu thích đang chờ bạn trong giỏ hàng và có thể sắp hết hàng.</p>");

            if (!string.IsNullOrWhiteSpace(couponCode))
            {
                sb.Append("<div style='background-color: #ecfdf5; border: 1px dashed #10b981; padding: 12px; border-radius: 6px; text-align: center; margin: 15px 0;'>");
                sb.Append($"<p style='margin: 0; color: #047857; font-weight: bold;'>Tặng bạn mã giảm giá: <span style='font-size: 20px; letter-spacing: 2px;'>{couponCode}</span></p>");
                sb.Append("</div>");
            }

            sb.Append("<table style='width: 100%; border-collapse: collapse; margin-top: 15px;'>");
            sb.Append("<tr style='background-color: #f8fafc; border-bottom: 2px solid #e2e8f0;'>");
            sb.Append("<th style='padding: 8px; text-align: left; color: #475569;'>Sản phẩm</th>");
            sb.Append("<th style='padding: 8px; text-align: center; color: #475569;'>SL</th>");
            sb.Append("<th style='padding: 8px; text-align: right; color: #475569;'>Đơn giá</th>");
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
                sb.Append($"<td style='padding: 8px; color: #1e293b;'>{name}</td>");
                sb.Append($"<td style='padding: 8px; text-align: center; color: #64748b;'>{item.Quantity}</td>");
                sb.Append($"<td style='padding: 8px; text-align: right; color: #1e293b;'>{price:N0} đ</td>");
                sb.Append("</tr>");
            }

            sb.Append($"<tr style='font-weight: bold; background-color: #f8fafc;'><td colspan='2' style='padding: 8px; text-align: right;'>Tổng cộng:</td><td style='padding: 8px; text-align: right; color: #ef4444;'>{total:N0} đ</td></tr>");
            sb.Append("</table>");

            sb.Append("<div style='text-align: center; margin-top: 25px;'>");
            sb.Append("<a href='http://localhost:5173/checkout' style='background-color: #2563eb; color: #ffffff; padding: 12px 28px; text-decoration: none; border-radius: 6px; font-weight: bold; display: inline-block;'>Hoàn Tất Thanh Toán</a>");
            sb.Append("</div>");
            sb.Append("</div>");

            return sb.ToString();
        }
    }
}

