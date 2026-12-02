using ECommerce_Application.Common.Interfaces;
using ECommerce_Domain.Entities;
using ECommerce_Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Crm.Features.Automation
{
    public static class AutomationExecutionEngine
    {
        public static async Task<int> RunAllTriggersAsync(
            IApplicationDbContext db,
            IEmailSender emailSender,
            CancellationToken ct = default)
        {
            var triggers = await db.AutomationTriggers
                .Where(t => t.IsEnabled)
                .ToListAsync(ct);

            if (!triggers.Any()) return 0;

            var sentCount = 0;
            var today = DateTime.UtcNow;

            foreach (var trigger in triggers)
            {
                if (trigger.EventType.Equals("Birthday", StringComparison.OrdinalIgnoreCase))
                {
                    sentCount += await ProcessBirthdayTriggerAsync(db, emailSender, trigger, today, ct);
                }
                else if (trigger.EventType.Equals("DormantCustomer", StringComparison.OrdinalIgnoreCase))
                {
                    sentCount += await ProcessDormantCustomerTriggerAsync(db, emailSender, trigger, today, ct);
                }
            }

            return sentCount;
        }

        private static async Task<int> ProcessBirthdayTriggerAsync(
            IApplicationDbContext db,
            IEmailSender emailSender,
            AutomationTrigger trigger,
            DateTime today,
            CancellationToken ct)
        {
            var todayMonth = today.Month;
            var todayDay = today.Day;

            // Find profiles with birthday today
            var birthdayProfiles = await db.UserProfiles
                .AsNoTracking()
                .Where(p => p.DateOfBirth.HasValue &&
                            p.DateOfBirth.Value.Month == todayMonth &&
                            p.DateOfBirth.Value.Day == todayDay)
                .ToListAsync(ct);

            if (!birthdayProfiles.Any()) return 0;

            var userIds = birthdayProfiles.Select(p => p.UserId).ToList();

            var userEmails = await db.Orders
                .AsNoTracking()
                .Where(o => userIds.Contains(o.UserId!) && o.Email != null)
                .GroupBy(o => o.UserId!)
                .Select(g => new { UserId = g.Key, Email = g.First().Email })
                .ToDictionaryAsync(x => x.UserId, x => x.Email, ct);

            var sent = 0;
            foreach (var profile in birthdayProfiles)
            {
                if (!userEmails.TryGetValue(profile.UserId, out var email) || string.IsNullOrWhiteSpace(email))
                    continue;

                var name = profile.FullName ?? "Quý khách";
                var voucher = trigger.CouponCodeTemplate ?? "HPBD-SPECIAL";

                var subject = $"🎂 Chúc mừng sinh nhật {name}! Món quà đặc biệt từ Cửa hàng";
                var body = $@"
                    <div style='font-family: Arial, sans-serif; padding: 20px; max-width: 600px; margin: 0 auto; border: 1px solid #fed7aa; border-radius: 8px; background: #fffaf5;'>
                        <h2 style='color: #ea580c; text-align: center;'>🎉 Chúc Mừng Sinh Nhật {name}! 🎉</h2>
                        <p style='color: #431407; font-size: 15px;'>Kính chúc bạn một ngày sinh nhật thật nhiều niềm vui, hạnh phúc và ngập tràn may mắn!</p>
                        <p style='color: #431407;'>Để tri ân sự đồng hành của bạn, chúng tôi gửi tặng bạn mã ưu đãi sinh nhật độc quyền:</p>
                        <div style='background-color: #ffedd5; border: 2px dashed #f97316; padding: 15px; text-align: center; border-radius: 6px; margin: 20px 0;'>
                            <span style='font-size: 24px; font-weight: bold; color: #c2410c; letter-spacing: 2px;'>{voucher}</span>
                        </div>
                        <p style='color: #7c2d12; font-size: 13px; text-align: center;'>Áp dụng khi thanh toán đơn hàng tiếp theo trên website của chúng tôi.</p>
                        <div style='text-align: center; margin-top: 25px;'>
                            <a href='http://localhost:5173' style='background: #ea580c; color: #fff; padding: 12px 28px; text-decoration: none; border-radius: 6px; font-weight: bold; display: inline-block;'>Mua Sắm Ngay</a>
                        </div>
                    </div>";

                try
                {
                    await emailSender.SendEmailAsync(email, subject, body);
                    sent++;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Birthday Automation Error] {ex.Message}");
                }
            }

            return sent;
        }

        private static async Task<int> ProcessDormantCustomerTriggerAsync(
            IApplicationDbContext db,
            IEmailSender emailSender,
            AutomationTrigger trigger,
            DateTime today,
            CancellationToken ct)
        {
            var sixtyDaysAgo = today.AddDays(-60);
            var ninetyDaysAgo = today.AddDays(-90);

            // Find users whose last order was between 60 and 90 days ago
            var dormantUserGroups = await db.Orders
                .AsNoTracking()
                .Where(o => o.UserId != null &&
                            (o.Status == (byte)OrderStatus.Completed || o.Status == (byte)OrderStatus.Delivered))
                .GroupBy(o => o.UserId!)
                .Select(g => new
                {
                    UserId = g.Key,
                    LastOrder = g.Max(x => x.CreatedAt),
                    Email = g.First().Email
                })
                .Where(x => x.LastOrder <= sixtyDaysAgo && x.LastOrder >= ninetyDaysAgo)
                .Take(50)
                .ToListAsync(ct);

            if (!dormantUserGroups.Any()) return 0;

            var userIds = dormantUserGroups.Select(x => x.UserId).ToList();
            var profiles = await db.UserProfiles
                .AsNoTracking()
                .Where(p => userIds.Contains(p.UserId))
                .ToDictionaryAsync(p => p.UserId, ct);

            var sent = 0;
            var voucher = trigger.CouponCodeTemplate ?? "COMEBACK50";

            foreach (var user in dormantUserGroups)
            {
                if (string.IsNullOrWhiteSpace(user.Email)) continue;

                profiles.TryGetValue(user.UserId, out var profile);
                var name = profile?.FullName ?? "Quý khách";

                var subject = $"Chúng tôi nhớ bạn, {name}! Nhận ngay ưu đãi quay lại";
                var body = $@"
                    <div style='font-family: Arial, sans-serif; padding: 20px; max-width: 600px; margin: 0 auto; border: 1px solid #e0e7ff; border-radius: 8px; background: #f8fafc;'>
                        <h2 style='color: #4338ca;'>Đã lâu không gặp bạn, {name}!</h2>
                        <p style='color: #334155; font-size: 15px;'>Cửa hàng đã cập nhật thêm rất nhiều bộ sưu tập mới đang chờ bạn khám phá.</p>
                        <p style='color: #334155;'>Tặng riêng bạn mã giảm giá quay lại đặc biệt:</p>
                        <div style='background-color: #e0e7ff; border: 2px dashed #6366f1; padding: 15px; text-align: center; border-radius: 6px; margin: 20px 0;'>
                            <span style='font-size: 24px; font-weight: bold; color: #3730a3; letter-spacing: 2px;'>{voucher}</span>
                        </div>
                        <div style='text-align: center; margin-top: 25px;'>
                            <a href='http://localhost:5173' style='background: #4f46e5; color: #fff; padding: 12px 28px; text-decoration: none; border-radius: 6px; font-weight: bold; display: inline-block;'>Khám Phá Sản Phẩm Mới</a>
                        </div>
                    </div>";

                try
                {
                    await emailSender.SendEmailAsync(user.Email, subject, body);
                    sent++;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Dormant Automation Error] {ex.Message}");
                }
            }

            return sent;
        }
    }
}

