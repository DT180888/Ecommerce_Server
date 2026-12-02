using ECommerce_Application.Common.Interfaces;
using ECommerce_API.Common.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Web;

namespace ECommerce_API.Modules.Payments.Gateways
{
    [RegisterScoped]
    public class SePayGateway : IPaymentGateway
    {
        private readonly SePayOptions _options;
        private readonly ILogger<SePayGateway> _logger;
        private readonly string _apiBaseUrl;

        public SePayGateway(IConfiguration configuration, ILogger<SePayGateway> logger)
        {
            _options = configuration.GetSection("SePay").Get<SePayOptions>() ?? new SePayOptions();
            _logger = logger;
            _apiBaseUrl = configuration["ApiBaseUrl"] ?? "http://10.0.2.2:5152";
        }

        public Task<string> CreatePaymentUrlAsync(long orderId, long amountMinor, string returnUrl)
        {
            if (string.IsNullOrWhiteSpace(_options.AccountNumber))
            {
                throw new InvalidOperationException("Chưa cấu hình 'SePay:AccountNumber' trong user-secrets hoặc appsettings.json.");
            }

            // Tạo link ảnh mã VietQR trực tiếp của SePay tới tài khoản Sacombank
            // Format: https://qr.sepay.vn/img?bank={Bank}&acc={AccountNumber}&amount={Amount}&des=ORD{orderId}
            var bank = HttpUtility.UrlEncode(_options.Bank);
            var acc = HttpUtility.UrlEncode(_options.AccountNumber);
            var des = HttpUtility.UrlEncode($"ORD{orderId}");

            var sepayQrImageUrl = $"https://qr.sepay.vn/img?bank={bank}&acc={acc}&amount={amountMinor}&des={des}";

            return Task.FromResult(sepayQrImageUrl);
        }

        public Task<(bool IsSuccess, string? ProviderRef, string? Message)> ProcessCallbackAsync(Dictionary<string, string> data)
        {
            // SePay VietQR does not sign browser redirect callbacks.
            // Payment verification must only happen server-to-server via POST /api/v1/payments/webhook.
            return Task.FromResult<(bool, string?, string?)>((false, null, "SePay chỉ hỗ trợ xác nhận thanh toán qua Webhook server-to-server."));
        }
    }
}
