using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Contracts.Events;
using ECommerce_API.Common.Models;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.CRM.Features.Ingestion
{
    /// <summary>
    /// Headless Ingestion Gate: Cổng Webhook HTTP để cắm rút các hệ thống bên ngoài
    /// (Shopify, WooCommerce, POS Offline, Website đối tác...) vào hệ thống CRM.
    /// Nhận JSON -> Xác thực API Key -> Dispatch vào MediatR Event Bus nội bộ.
    /// </summary>
    public static class CrmIngestionEndpoints
    {
        public sealed record IngestEventRequest(
            string EventType,
            string? Source,
            JsonElement Payload
        );

        public sealed record IngestBatchRequest(
            List<IngestEventRequest> Events
        );

        public sealed record IngestResultDto(
            string EventType,
            string Source,
            bool Success,
            string Message,
            DateTime ProcessedAt
        );

        // Payload definitions for deserialization
        public sealed record OrderPlacedPayload(
            long OrderId,
            string? OrderNumber,
            long? CustomerId,
            string? UserId,
            string? CustomerName,
            string? CustomerEmail,
            string? CustomerPhone,
            long TotalAmountMinor,
            DateTime? PlacedAt,
            string? Channel
        );

        public sealed record OrderStatusChangedPayload(
            long OrderId,
            string? OrderNumber,
            long? CustomerId,
            byte OldStatus,
            byte NewStatus,
            string? StatusName,
            string? Note,
            DateTime? ChangedAt,
            string? ChangedByStaffId
        );

        public sealed record CustomerRegisteredPayload(
            string? UserId,
            string? Email,
            string? FullName,
            string? PhoneNumber,
            DateTime? RegisteredAt
        );

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                var group = app.MapGroup("api/v1/crm/ingest")
                    .WithTags("CRM Headless - Event Ingestion Gateway")
                    .AllowAnonymous(); // Uses custom API Key header validation

                // 1. Healthcheck / Ping
                group.MapGet("ping", (IConfiguration cfg, HttpContext ctx) =>
                {
                    if (!ValidateApiKey(ctx, cfg)) return Results.Unauthorized();
                    return Results.Ok(ApiResponse.Success(new
                    {
                        status = "Healthy",
                        service = "CRM Headless Ingestion Gateway",
                        timestamp = DateTime.UtcNow,
                        supportedEvents = new[] { "OrderPlaced", "OrderStatusChanged", "CustomerRegistered" }
                    }, "CRM Ingestion Gateway is online and ready."));
                })
                .WithName("CrmIngestionPing");

                // 2. Ingest Single Event
                group.MapPost("events", async (
                    IngestEventRequest req,
                    IPublisher publisher,
                    IConfiguration cfg,
                    HttpContext ctx,
                    CancellationToken ct) =>
                {
                    if (!ValidateApiKey(ctx, cfg))
                        return Results.Unauthorized();

                    var result = await ProcessSingleEventAsync(req, publisher, ct);
                    if (!result.Success)
                    {
                        return Results.BadRequest(ApiResponse.Fail(result.Message));
                    }

                    return Results.Ok(ApiResponse.Success(result, result.Message));
                })
                .WithName("CrmIngestSingleEvent");

                // 3. Ingest Batch Events
                group.MapPost("events/batch", async (
                    IngestBatchRequest batch,
                    IPublisher publisher,
                    IConfiguration cfg,
                    HttpContext ctx,
                    CancellationToken ct) =>
                {
                    if (!ValidateApiKey(ctx, cfg))
                        return Results.Unauthorized();

                    if (batch.Events == null || batch.Events.Count == 0)
                    {
                        return Results.BadRequest(ApiResponse.Fail("Danh sách sự kiện không được để trống."));
                    }

                    var results = new List<IngestResultDto>();
                    foreach (var evt in batch.Events)
                    {
                        var res = await ProcessSingleEventAsync(evt, publisher, ct);
                        results.Add(res);
                    }

                    return Results.Ok(ApiResponse.Success(results, $"Đã tiếp nhận {results.Count} sự kiện webhook."));
                })
                .WithName("CrmIngestBatchEvents");
            }

            private static bool ValidateApiKey(HttpContext ctx, IConfiguration cfg)
            {
                var expectedKey = cfg["Crm:IngestionApiKey"]?.Trim();
                if (string.IsNullOrWhiteSpace(expectedKey))
                    return false;

                var expectedBytes = Encoding.UTF8.GetBytes(expectedKey);

                bool Matches(string? candidate)
                {
                    if (string.IsNullOrWhiteSpace(candidate))
                        return false;
                    var candidateBytes = Encoding.UTF8.GetBytes(candidate.Trim());
                    return candidateBytes.Length == expectedBytes.Length &&
                           CryptographicOperations.FixedTimeEquals(candidateBytes, expectedBytes);
                }

                // Check Header: X-CRM-API-KEY or X-API-KEY
                if (ctx.Request.Headers.TryGetValue("X-CRM-API-KEY", out var headerKey) && Matches(headerKey.ToString()))
                    return true;

                if (ctx.Request.Headers.TryGetValue("X-API-KEY", out var altKey) && Matches(altKey.ToString()))
                    return true;

                // Check Bearer Token
                var authHeader = ctx.Request.Headers.Authorization.ToString();
                if (!string.IsNullOrWhiteSpace(authHeader) && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    var token = authHeader["Bearer ".Length..].Trim();
                    if (Matches(token)) return true;
                }

                return false;
            }

            private static async Task<IngestResultDto> ProcessSingleEventAsync(
                IngestEventRequest req,
                IPublisher publisher,
                CancellationToken ct)
            {
                var eventType = req.EventType?.Trim() ?? "";
                var source = req.Source?.Trim() ?? "ExternalWebhook";
                var now = DateTime.UtcNow;

                try
                {
                    if (eventType.Equals("OrderPlaced", StringComparison.OrdinalIgnoreCase))
                    {
                        var data = req.Payload.Deserialize<OrderPlacedPayload>(JsonOptions)
                            ?? throw new ArgumentException("Payload của sự kiện OrderPlaced không hợp lệ.");

                        var orderNum = string.IsNullOrWhiteSpace(data.OrderNumber) 
                            ? $"EXT-{data.OrderId}" 
                            : data.OrderNumber;

                        var custName = string.IsNullOrWhiteSpace(data.CustomerName) 
                            ? "Khách hàng ngoài" 
                            : data.CustomerName;

                        var integrationEvent = new OrderPlacedIntegrationEvent(
                            OrderId: data.OrderId,
                            OrderNumber: orderNum,
                            CustomerId: data.CustomerId,
                            UserId: data.UserId,
                            CustomerName: custName,
                            CustomerEmail: data.CustomerEmail,
                            CustomerPhone: data.CustomerPhone,
                            TotalAmountMinor: data.TotalAmountMinor,
                            PlacedAt: data.PlacedAt ?? now,
                            Channel: data.Channel ?? source
                        );

                        await publisher.Publish(integrationEvent, ct);

                        return new IngestResultDto(eventType, source, true, $"Đã xử lý OrderPlaced cho đơn #{orderNum}.", now);
                    }
                    else if (eventType.Equals("OrderStatusChanged", StringComparison.OrdinalIgnoreCase))
                    {
                        var data = req.Payload.Deserialize<OrderStatusChangedPayload>(JsonOptions)
                            ?? throw new ArgumentException("Payload của sự kiện OrderStatusChanged không hợp lệ.");

                        var orderNum = string.IsNullOrWhiteSpace(data.OrderNumber)
                            ? $"EXT-{data.OrderId}"
                            : data.OrderNumber;

                        var integrationEvent = new OrderStatusChangedIntegrationEvent(
                            OrderId: data.OrderId,
                            OrderNumber: orderNum,
                            CustomerId: data.CustomerId,
                            OldStatus: data.OldStatus,
                            NewStatus: data.NewStatus,
                            StatusName: data.StatusName ?? $"Status-{data.NewStatus}",
                            Note: data.Note,
                            ChangedAt: data.ChangedAt ?? now,
                            ChangedByStaffId: data.ChangedByStaffId
                        );

                        await publisher.Publish(integrationEvent, ct);

                        return new IngestResultDto(eventType, source, true, $"Đã xử lý OrderStatusChanged cho đơn #{orderNum}.", now);
                    }
                    else if (eventType.Equals("CustomerRegistered", StringComparison.OrdinalIgnoreCase))
                    {
                        var data = req.Payload.Deserialize<CustomerRegisteredPayload>(JsonOptions)
                            ?? throw new ArgumentException("Payload của sự kiện CustomerRegistered không hợp lệ.");

                        if (string.IsNullOrWhiteSpace(data.UserId) && string.IsNullOrWhiteSpace(data.Email))
                        {
                            throw new ArgumentException("CustomerRegistered yêu cầu tối thiểu UserId hoặc Email.");
                        }

                        var userId = data.UserId ?? Guid.NewGuid().ToString();
                        var email = data.Email ?? $"{userId}@external.customer";
                        var fullName = string.IsNullOrWhiteSpace(data.FullName) ? "Khách hàng mới" : data.FullName;

                        var integrationEvent = new CustomerRegisteredIntegrationEvent(
                            UserId: userId,
                            Email: email,
                            FullName: fullName,
                            PhoneNumber: data.PhoneNumber,
                            RegisteredAt: data.RegisteredAt ?? now
                        );

                        await publisher.Publish(integrationEvent, ct);

                        return new IngestResultDto(eventType, source, true, $"Đã xử lý CustomerRegistered cho khách {email}.", now);
                    }
                    else
                    {
                        return new IngestResultDto(eventType, source, false, 
                            $"Không hỗ trợ eventType '{eventType}'. Các loại hỗ trợ: OrderPlaced, OrderStatusChanged, CustomerRegistered.", now);
                    }
                }
                catch (Exception ex)
                {
                    return new IngestResultDto(eventType, source, false, $"Lỗi xử lý sự kiện: {ex.Message}", now);
                }
            }
        }
    }
}

