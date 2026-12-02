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
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Crm.Features.Automation
{
    public static class AutomationTriggersEndpoints
    {
        public sealed record AutomationTriggerDto(
            int Id,
            string TriggerName,
            string EventType,
            string Channel,
            string TemplateContent,
            string? CouponCodeTemplate,
            bool IsEnabled,
            DateTime UpdatedAt
        );

        public sealed record CreateTriggerRequest(
            string TriggerName,
            string EventType,
            string Channel,
            string TemplateContent,
            string? CouponCodeTemplate,
            bool? IsEnabled
        );

        public sealed record UpdateTriggerRequest(
            string TriggerName,
            string Channel,
            string TemplateContent,
            string? CouponCodeTemplate
        );

        public sealed record ToggleTriggerRequest(bool IsEnabled);

        // --- HANDLER & ENDPOINT ---
        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                var group = app.MapGroup("api/v1/admin/automation/triggers")
                    .WithTags("Admin CRM - Marketing Automation")
                    .RequireAuthorization(Permissions.Crm.ManageAutomation);

                // 1. List triggers
                group.MapGet("", async (IApplicationDbContext db, CancellationToken ct) =>
                {
                    var items = await db.AutomationTriggers
                        .AsNoTracking()
                        .OrderBy(t => t.Id)
                        .Select(t => new AutomationTriggerDto(
                            t.Id,
                            t.TriggerName,
                            t.EventType,
                            t.Channel,
                            t.TemplateContent,
                            t.CouponCodeTemplate,
                            t.IsEnabled,
                            t.UpdatedAt
                        ))
                        .ToListAsync(ct);

                    return Results.Ok(ApiResponse.Success(items));
                })
                .WithName("ListAutomationTriggers");

                // 2. Create trigger
                group.MapPost("", async (
                    CreateTriggerRequest req,
                    IApplicationDbContext db,
                    CancellationToken ct) =>
                {
                    var trigger = new AutomationTrigger
                    {
                        TriggerName = req.TriggerName.Trim(),
                        EventType = req.EventType.Trim(),
                        Channel = string.IsNullOrWhiteSpace(req.Channel) ? "Email" : req.Channel.Trim(),
                        TemplateContent = req.TemplateContent.Trim(),
                        CouponCodeTemplate = req.CouponCodeTemplate?.Trim(),
                        IsEnabled = req.IsEnabled ?? true,
                        UpdatedAt = DateTime.UtcNow
                    };

                    db.AutomationTriggers.Add(trigger);
                    await db.SaveChangesAsync(ct);

                    var dto = new AutomationTriggerDto(
                        trigger.Id,
                        trigger.TriggerName,
                        trigger.EventType,
                        trigger.Channel,
                        trigger.TemplateContent,
                        trigger.CouponCodeTemplate,
                        trigger.IsEnabled,
                        trigger.UpdatedAt
                    );

                    return Results.Ok(ApiResponse.Success(dto, "Tạo kịch bản tự động hóa thành công."));
                })
                .WithName("CreateAutomationTrigger");

                // 3. Update trigger
                group.MapPut("{id:int}", async (
                    int id,
                    UpdateTriggerRequest req,
                    IApplicationDbContext db,
                    CancellationToken ct) =>
                {
                    var trigger = await db.AutomationTriggers.FirstOrDefaultAsync(t => t.Id == id, ct);
                    if (trigger is null)
                        return Results.NotFound(ApiResponse.Fail($"Không tìm thấy trigger #{id}."));

                    trigger.TriggerName = req.TriggerName.Trim();
                    trigger.Channel = req.Channel.Trim();
                    trigger.TemplateContent = req.TemplateContent.Trim();
                    trigger.CouponCodeTemplate = req.CouponCodeTemplate?.Trim();
                    trigger.UpdatedAt = DateTime.UtcNow;

                    await db.SaveChangesAsync(ct);
                    return Results.Ok(ApiResponse.Success("Cập nhật kịch bản thành công."));
                })
                .WithName("UpdateAutomationTrigger");

                // 4. Toggle trigger status
                group.MapPatch("{id:int}/toggle", async (
                    int id,
                    ToggleTriggerRequest req,
                    IApplicationDbContext db,
                    CancellationToken ct) =>
                {
                    var trigger = await db.AutomationTriggers.FirstOrDefaultAsync(t => t.Id == id, ct);
                    if (trigger is null)
                        return Results.NotFound(ApiResponse.Fail($"Không tìm thấy trigger #{id}."));

                    trigger.IsEnabled = req.IsEnabled;
                    trigger.UpdatedAt = DateTime.UtcNow;

                    await db.SaveChangesAsync(ct);
                    var msg = req.IsEnabled ? "Đã kích hoạt kịch bản." : "Đã tạm dừng kịch bản.";
                    return Results.Ok(ApiResponse.Success(msg));
                })
                .WithName("ToggleAutomationTrigger");

                // 5. Run triggers on-demand
                group.MapPost("run-now", async (
                    IApplicationDbContext db,
                    IEmailSender emailSender,
                    CancellationToken ct) =>
                {
                    var sentCount = await AutomationExecutionEngine.RunAllTriggersAsync(db, emailSender, ct);
                    return Results.Ok(ApiResponse.Success($"Đã quét và gửi thành công {sentCount} thông điệp tiếp thị tự động."));
                })
                .WithName("RunAutomationTriggersNow");
            }
        }
    }
}

