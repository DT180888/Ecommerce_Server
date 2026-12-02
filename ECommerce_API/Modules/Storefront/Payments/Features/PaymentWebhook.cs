using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Models;
using ECommerce_API.Modules.Payments.Contracts.Events;
using ECommerce_Domain.Entities;
using ECommerce_Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Payments.Features
{
    using ECommerce_Application.Common.Interfaces;

    public static class PaymentWebhook
    {
        // DTO đại diện cho Payload nhận từ SePay (Khớp 100% các trường thực tế: transferAmount, content, referenceCode)
        public sealed record SePayWebhookRequest
        {
            [System.Text.Json.Serialization.JsonPropertyName("id")]
            public long Id { get; init; }

            [System.Text.Json.Serialization.JsonPropertyName("gateway")]
            public string? Gateway { get; init; }

            [System.Text.Json.Serialization.JsonPropertyName("transactionDate")]
            public string? TransactionDate { get; init; }

            [System.Text.Json.Serialization.JsonPropertyName("accountNumber")]
            public string? AccountNumber { get; init; }

            [System.Text.Json.Serialization.JsonPropertyName("subAccount")]
            public string? SubAccount { get; init; }

            [System.Text.Json.Serialization.JsonPropertyName("transferAmount")]
            public long TransferAmount { get; init; }

            [System.Text.Json.Serialization.JsonPropertyName("transfer_amount")]
            public long TransferAmountSnake { get; init; }

            [System.Text.Json.Serialization.JsonPropertyName("amountIn")]
            public long AmountIn { get; init; }

            [System.Text.Json.Serialization.JsonPropertyName("amount_in")]
            public long AmountInSnake { get; init; }

            public long EffectiveAmountIn => TransferAmount > 0 ? TransferAmount : 
                                            TransferAmountSnake > 0 ? TransferAmountSnake : 
                                            AmountIn > 0 ? AmountIn : AmountInSnake;

            [System.Text.Json.Serialization.JsonPropertyName("amountOut")]
            public long AmountOut { get; init; }

            [System.Text.Json.Serialization.JsonPropertyName("amount_out")]
            public long AmountOutSnake { get; init; }

            [System.Text.Json.Serialization.JsonPropertyName("accumulated")]
            public long Accumulated { get; init; }

            [System.Text.Json.Serialization.JsonPropertyName("code")]
            public string? Code { get; init; }

            [System.Text.Json.Serialization.JsonPropertyName("content")]
            public string? Content { get; init; }

            [System.Text.Json.Serialization.JsonPropertyName("transactionContent")]
            public string? TransactionContent { get; init; }

            [System.Text.Json.Serialization.JsonPropertyName("transaction_content")]
            public string? TransactionContentSnake { get; init; }

            [System.Text.Json.Serialization.JsonPropertyName("description")]
            public string? Description { get; init; }

            public string? EffectiveContent => !string.IsNullOrWhiteSpace(Content) ? Content :
                                               !string.IsNullOrWhiteSpace(TransactionContent) ? TransactionContent :
                                               !string.IsNullOrWhiteSpace(TransactionContentSnake) ? TransactionContentSnake :
                                               !string.IsNullOrWhiteSpace(Description) ? Description : Code;

            [System.Text.Json.Serialization.JsonPropertyName("referenceCode")]
            public string? ReferenceCode { get; init; }

            [System.Text.Json.Serialization.JsonPropertyName("reference_code")]
            public string? ReferenceCodeSnake { get; init; }

            [System.Text.Json.Serialization.JsonPropertyName("referenceNumber")]
            public string? ReferenceNumber { get; init; }

            [System.Text.Json.Serialization.JsonPropertyName("reference_number")]
            public string? ReferenceNumberSnake { get; init; }

            public string? EffectiveRef => !string.IsNullOrWhiteSpace(ReferenceCode) ? ReferenceCode :
                                           !string.IsNullOrWhiteSpace(ReferenceCodeSnake) ? ReferenceCodeSnake :
                                           !string.IsNullOrWhiteSpace(ReferenceNumber) ? ReferenceNumber :
                                           !string.IsNullOrWhiteSpace(ReferenceNumberSnake) ? ReferenceNumberSnake : "SePay-Ref";

            [System.Text.Json.Serialization.JsonPropertyName("body")]
            public string? Body { get; init; }
        }

        public sealed record Command(SePayWebhookRequest Payload, string RawBody, string? AuthHeader) : IRequest<(bool IsSuccess, string Message)>;

        internal sealed class Handler(
            IApplicationDbContext db,
            IConfiguration configuration,
            IHostEnvironment environment,
            IEmailSender emailSender,
            IEmailTemplateService emailTemplateService,
            IMediator mediator,
            ILogger<Handler> logger
        ) : IRequestHandler<Command, (bool, string)>
        {
            public async Task<(bool, string)> Handle(Command request, CancellationToken ct)
            {
                var payload = request.Payload;
                if (payload == null)
                    return (false, "Empty webhook payload.");

                try
                {
                    // 1. Kiểm tra API Key từ Header (bắt buộc trên môi trường Production/Staging)
                    var configuredApiKey = configuration["SePay:ApiKey"]?.Trim();
                    bool hasValidConfiguredKey = !string.IsNullOrWhiteSpace(configuredApiKey)
                        && !configuredApiKey.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase);

                    if (!hasValidConfiguredKey)
                    {
                        if (!environment.IsDevelopment())
                        {
                            logger.LogError("SePay:ApiKey chưa được cấu hình trên môi trường {Environment}. Từ chối webhook.", environment.EnvironmentName);
                            return (false, "Unauthorized: SePay API Key is not configured.");
                        }
                    }
                    else
                    {
                        var providedKey = ExtractApiKey(request.AuthHeader);
                        if (string.IsNullOrEmpty(providedKey) || !FixedTimeEquals(providedKey, configuredApiKey!))
                        {
                            logger.LogWarning("Chữ ký/ApiKey Webhook SePay không hợp lệ.");
                            return (false, "Unauthorized: Invalid API Key.");
                        }
                    }

                    // 2. Kiểm tra giao dịch nhận tiền (amountIn / transferAmount > 0)
                    long amountIn = payload.EffectiveAmountIn;
                    if (amountIn <= 0)
                    {
                        logger.LogWarning("Bỏ qua Webhook vì không phải giao dịch nhận tiền (AmountIn: {AmountIn})", amountIn);
                        return (true, "Ignored: Not a credit transaction (amountIn <= 0).");
                    }

                    // 3. Trích xuất mã đơn hàng từ content, transactionContent, description hoặc code
                    string content = payload.EffectiveContent ?? payload.Body ?? "";

                    var match = Regex.Match(content, @"ORD-?([A-Za-z0-9]+)", RegexOptions.IgnoreCase);
                    if (!match.Success)
                    {
                        logger.LogWarning("Không tìm thấy mã đơn hàng (ORD...) trong nội dung SePay: {Content}", content);
                        return (false, "Cannot extract order number from transaction content.");
                    }

                    string extractedCode = match.Groups[1].Value;
                    long.TryParse(extractedCode, out var parsedOrderId);

                    var order = await db.Orders
                        .Include(o => o.Payments)
                        .Include(o => o.OrderItems)
                        .FirstOrDefaultAsync(o => 
                            (parsedOrderId > 0 && o.OrderId == parsedOrderId) ||
                            o.OrderNumber == extractedCode ||
                            o.OrderNumber == $"ORD-{extractedCode}" ||
                            o.OrderNumber == $"ORD{extractedCode}", ct);

                    if (order == null)
                    {
                        logger.LogWarning("Không tìm thấy đơn hàng trong Database cho mã: {ExtractedCode} (Nội dung: {Content})", extractedCode, content);
                        return (false, $"Order with code '{extractedCode}' not found.");
                    }

                    // 4. Cơ chế Idempotency: Kiểm tra nếu đơn hàng đã được báo thanh toán thành công trước đó
                    if (order.Status == (byte)OrderStatus.Paid || order.Status == (byte)OrderStatus.Completed)
                    {
                        logger.LogInformation("Đơn hàng #{OrderId} ({OrderNumber}) đã ở trạng thái Đã Thanh Toán trước đó.", order.OrderId, order.OrderNumber);
                        return (true, "Order is already marked as paid.");
                    }

                    // 4b. Chặn đơn đã hủy hoặc hoàn tiền
                    if (order.Status == (byte)OrderStatus.Cancelled || order.Status == (byte)OrderStatus.Refunded)
                    {
                        logger.LogWarning("Nhận Webhook SePay cho đơn hàng #{OrderId} ({OrderNumber}) nhưng đơn đã ở trạng thái {Status}. Cần CSKH đối soát.",
                            order.OrderId, order.OrderNumber, (OrderStatus)order.Status);
                        return (false, "Order is cancelled or refunded.");
                    }

                    // 4c. Kiểm tra đủ số tiền thanh toán so với tổng đơn hàng
                    if (!order.TotalMinor.HasValue || order.TotalMinor.Value <= 0)
                    {
                        logger.LogError("Đơn hàng #{OrderId} không có TotalMinor hợp lệ.", order.OrderId);
                        return (false, "Order total amount is invalid.");
                    }

                    if (amountIn < order.TotalMinor.Value)
                    {
                        logger.LogWarning("Thanh toán thiếu tiền cho đơn #{OrderId} ({OrderNumber}): nhận {AmountIn}, cần tối thiểu {ExpectedTotal}.",
                            order.OrderId, order.OrderNumber, amountIn, order.TotalMinor.Value);
                        return (false, $"Insufficient payment amount. Expected at least {order.TotalMinor.Value}, received {amountIn}.");
                    }

                    string referenceNum = payload.EffectiveRef ?? "SePay-Ref";

                    if (db is not DbContext dbContext)
                    {
                        throw new InvalidOperationException("Database context is not a DbContext.");
                    }

                    Payment payment;
                    await using var transaction = await dbContext.Database.BeginTransactionAsync(ct);
                    try
                    {
                        payment = order.Payments
                            .Where(p => p.Status == (byte)PaymentStatus.Pending)
                            .OrderByDescending(p => p.CreatedAt)
                            .FirstOrDefault() ?? new Payment
                            {
                                OrderId = order.OrderId,
                                Provider = "SePay",
                                AmountMinor = amountIn,
                                CreatedAt = DateTime.UtcNow
                            };

                        if (payment.PaymentId == 0)
                        {
                            db.Payments.Add(payment);
                        }

                        var now = DateTime.UtcNow;
                        payment.AmountMinor = amountIn;
                        payment.Status = (byte)PaymentStatus.Paid;
                        payment.PaidAt = now;
                        payment.ProviderRef = referenceNum;
                        payment.RawPayload = request.RawBody;

                        order.Status = (byte)OrderStatus.Paid;
                        order.PaidAt = now;

                        // 5. Cập nhật số lượng tồn kho (Trừ OnHand và giải phóng Reserved)
                        var skuIds = order.OrderItems.Select(i => i.SkuId).Distinct().ToList();
                        var inventories = await db.Inventories
                            .Where(i => skuIds.Contains(i.SkuId))
                            .ToListAsync(ct);

                        foreach (var item in order.OrderItems)
                        {
                            var inv = inventories.FirstOrDefault(i => i.SkuId == item.SkuId);
                            if (inv != null)
                            {
                                inv.QuantityOnHand = Math.Max(0, inv.QuantityOnHand - item.Qty);
                                inv.QuantityReserved = Math.Max(0, inv.QuantityReserved - item.Qty);
                                inv.UpdatedAt = now;
                            }
                        }

                        await db.SaveChangesAsync(ct);
                        await transaction.CommitAsync(ct);
                    }
                    catch (DbUpdateConcurrencyException ex)
                    {
                        await transaction.RollbackAsync(ct);
                        logger.LogError(ex, "Xung đột tồn kho khi xử lý Webhook SePay cho đơn hàng #{OrderId}", order.OrderId);
                        return (false, "Concurrency error during inventory update.");
                    }
                    catch
                    {
                        await transaction.RollbackAsync(ct);
                        throw;
                    }

                    logger.LogInformation("Xử lý Webhook SePay thành công cho đơn hàng #{OrderId}", order.OrderId);

                    // Phát tán Event nội bộ thông báo thanh toán thành công
                    await mediator.Publish(new PaymentSucceededEvent(
                        order.OrderId,
                        payment.PaymentId,
                        payment.Provider,
                        payment.ProviderRef,
                        payment.AmountMinor,
                        payment.PaidAt!.Value
                    ), ct);

                    // Gửi Email xác nhận thanh toán thành công
                    if (!string.IsNullOrWhiteSpace(order.Email))
                    {
                        _ = Task.Run(async () =>
                        {
                            try
                            {
                                var html = emailTemplateService.BuildOrderPaymentSuccessHtml(order);
                                await emailSender.SendEmailAsync(order.Email, $"[E-Commerce] Xác nhận thanh toán thành công #{order.OrderNumber} 🎉", html);
                            }
                            catch (Exception ex)
                            {
                                logger.LogError(ex, "Lỗi khi gửi email xác nhận thanh toán cho đơn hàng #{OrderId}", order.OrderId);
                            }
                        });
                    }

                    return (true, "Success");
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Lỗi bất ngờ khi xử lý Webhook SePay.");
                    return (false, $"Internal error: {ex.Message}");
                }
            }

            private static string? ExtractApiKey(string? authHeader)
            {
                if (string.IsNullOrWhiteSpace(authHeader)) return null;
                var trimmed = authHeader.Trim();
                if (trimmed.StartsWith("Apikey ", StringComparison.OrdinalIgnoreCase))
                    return trimmed["Apikey ".Length..].Trim();
                if (trimmed.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                    return trimmed["Bearer ".Length..].Trim();
                return trimmed;
            }

            private static bool FixedTimeEquals(string a, string b)
            {
                var aBytes = Encoding.UTF8.GetBytes(a);
                var bBytes = Encoding.UTF8.GetBytes(b);
                return CryptographicOperations.FixedTimeEquals(aBytes, bBytes);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                var handler = async (
                    [FromBody] SePayWebhookRequest req,
                    HttpContext context,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var rawBody = JsonSerializer.Serialize(req);
                    var authHeader = context.Request.Headers["Authorization"].ToString();

                    var (isSuccess, message) = await mediator.Send(new Command(req, rawBody, authHeader), ct);

                    if (isSuccess)
                    {
                        return Results.Ok(new { success = true, message });
                    }

                    return Results.BadRequest(new { success = false, message });
                };

                app.MapPost("api/v1/payments/webhook", handler)
                    .WithName("PaymentWebhook")
                    .WithTags("Payments")
                    .AllowAnonymous();

                // Backward compatibility alias
                app.MapPost("api/v1/payment/webhook", handler)
                    .ExcludeFromDescription()
                    .AllowAnonymous();
            }
        }
    }
}
