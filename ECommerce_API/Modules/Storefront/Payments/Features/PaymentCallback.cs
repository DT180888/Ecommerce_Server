using ECommerce_API.Common.Abstractions;
using ECommerce_Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Web;

namespace ECommerce_API.Modules.Payments.Features
{
    public static class PaymentCallback
    {
        public sealed record Command(Dictionary<string, string> QueryData)
            : IRequest<(bool IsSuccess, string Message, long? OrderId, string? ReturnUrl)>;

        internal sealed class Handler(
            IApplicationDbContext db,
            IConfiguration configuration,
            IHostEnvironment environment
        ) : IRequestHandler<Command, (bool, string, long?, string?)>
        {
            public async Task<(bool, string, long?, string?)> Handle(Command request, CancellationToken ct)
            {
                string? orderIdStr = null;
                if (request.QueryData.TryGetValue("orderId", out var queryOrderId))
                {
                    orderIdStr = queryOrderId;
                }
                else if (request.QueryData.TryGetValue("vnp_TxnRef", out var vnpTxnRef))
                {
                    orderIdStr = vnpTxnRef;
                }

                string? requestedReturnUrl = null;
                if (request.QueryData.TryGetValue("returnUrl", out var queryReturnUrl))
                {
                    requestedReturnUrl = queryReturnUrl;
                }
                else if (request.QueryData.TryGetValue("fe_ReturnUrl", out var feReturnUrl))
                {
                    requestedReturnUrl = feReturnUrl;
                }

                var safeReturnUrl = ResolveSafeReturnUrl(requestedReturnUrl, configuration, environment);

                if (string.IsNullOrEmpty(orderIdStr) || !long.TryParse(orderIdStr, out var orderId))
                {
                    return (false, "Invalid Order Id", null, safeReturnUrl);
                }

                // Read-only status check: NEVER mutate payment/order/inventory state from unverified browser query params.
                // Payment confirmation MUST happen server-to-server via POST /api/v1/payments/webhook.
                var order = await db.Orders
                    .AsNoTracking()
                    .FirstOrDefaultAsync(o => o.OrderId == orderId, ct);

                if (order == null)
                {
                    return (false, "Order not found", orderId, safeReturnUrl);
                }

                bool isPaid = order.Status == (byte)OrderStatus.Paid || order.Status == (byte)OrderStatus.Completed;
                var message = isPaid
                    ? "Thanh toán đã được xác nhận"
                    : "Đơn hàng chưa được xác nhận thanh toán";

                return (isPaid, message, orderId, safeReturnUrl);
            }

            private static string ResolveSafeReturnUrl(
                string? requestedReturnUrl,
                IConfiguration configuration,
                IHostEnvironment environment)
            {
                var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
                if (allowedOrigins.Length == 0 && environment.IsDevelopment())
                {
                    allowedOrigins = new[] { "http://localhost:5173", "https://localhost:5173", "http://localhost:5174", "https://localhost:5174" };
                }

                var defaultFallback = allowedOrigins.FirstOrDefault() ?? "/";

                if (string.IsNullOrWhiteSpace(requestedReturnUrl))
                {
                    return defaultFallback;
                }

                if (Uri.TryCreate(requestedReturnUrl, UriKind.Absolute, out var uri))
                {
                    var origin = uri.GetLeftPart(UriPartial.Authority);
                    if (allowedOrigins.Any(a => string.Equals(a.TrimEnd('/'), origin.TrimEnd('/'), StringComparison.OrdinalIgnoreCase)))
                    {
                        return requestedReturnUrl;
                    }
                }

                return defaultFallback;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                var handler = async (
                    HttpContext context,
                    ISender mediator) =>
                {
                    var queryData = context.Request.Query.ToDictionary(x => x.Key, x => x.Value.ToString());
                    var (isSuccess, message, orderId, returnUrl) = await mediator.Send(new Command(queryData));

                    var separator = returnUrl!.Contains('?') ? "&" : "?";
                    var feRedirectUrl = $"{returnUrl}{separator}status={(isSuccess ? "success" : "fail")}&orderId={orderId}&message={HttpUtility.UrlEncode(message)}";

                    return Results.Redirect(feRedirectUrl);
                };

                app.MapGet("api/v1/payments/callback", handler)
                    .WithName("PaymentCallback")
                    .WithTags("Payments");

                // Backward compatibility alias
                app.MapGet("api/v1/payment/callback", handler)
                    .ExcludeFromDescription();
            }
        }
    }
}
