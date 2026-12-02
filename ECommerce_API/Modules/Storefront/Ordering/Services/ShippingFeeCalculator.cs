using System.Globalization;
using System.Text;
using ECommerce_API.Modules.Ordering.Contracts;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ECommerce_API.Modules.Ordering.Services;

public class ShippingFeeCalculator : IShippingFeeCalculator
{
    private readonly ShippingOptions _options;
    private readonly ILogger<ShippingFeeCalculator> _logger;

    public ShippingFeeCalculator(
        IOptions<ShippingOptions> options,
        ILogger<ShippingFeeCalculator> logger)
    {
        _options = options.Value ?? new ShippingOptions();
        _logger = logger;
    }

    public ShippingFeeResult CalculateShippingFee(
        string? city,
        string? state = null,
        long subtotalMinor = 0,
        int totalQuantity = 1)
    {
        // 1. Kiểm tra chính sách Miễn phí vận chuyển (Freeship)
        if (_options.FreeShippingThresholdMinor > 0 && subtotalMinor >= _options.FreeShippingThresholdMinor)
        {
            _logger.LogInformation(
                "Áp dụng Freeship cho đơn hàng có Subtotal: {SubtotalMinor} (ngưỡng: {Threshold})",
                subtotalMinor,
                _options.FreeShippingThresholdMinor);

            return new ShippingFeeResult(
                FeeMinor: 0,
                IsFreeShipping: true,
                TierName: $"Miễn phí vận chuyển (Đơn từ {_options.FreeShippingThresholdMinor:N0}₫)",
                EstimatedDelivery: "2 - 4 ngày"
            );
        }

        // 2. Chuẩn hóa tên Tỉnh / Thành phố
        var normCity = Normalize(city);
        var normState = Normalize(state);

        if (string.IsNullOrWhiteSpace(normCity) && string.IsNullOrWhiteSpace(normState))
        {
            return new ShippingFeeResult(
                FeeMinor: _options.DefaultFeeMinor,
                IsFreeShipping: false,
                TierName: "Giao hàng tiêu chuẩn",
                EstimatedDelivery: "2 - 4 ngày"
            );
        }

        // 3. Phân loại Nội thành (Hà Nội, TP.HCM, Đà Nẵng) vs Liên tỉnh
        if (IsInnerCity(normCity) || IsInnerCity(normState))
        {
            return new ShippingFeeResult(
                FeeMinor: _options.InnerCityFeeMinor,
                IsFreeShipping: false,
                TierName: "Giao hàng nội thành (Hà Nội / TP.HCM / Đà Nẵng)",
                EstimatedDelivery: "1 - 2 ngày"
            );
        }

        return new ShippingFeeResult(
            FeeMinor: _options.OuterProvinceFeeMinor,
            IsFreeShipping: false,
            TierName: "Giao hàng liên tỉnh",
            EstimatedDelivery: "3 - 5 ngày"
        );
    }

    private static bool IsInnerCity(string normalized)
    {
        if (string.IsNullOrWhiteSpace(normalized)) return false;

        return normalized.Contains("ho chi minh")
            || normalized.Contains("hcm")
            || normalized.Contains("sai gon")
            || normalized.Contains("saigon")
            || normalized.Contains("ha noi")
            || normalized.Contains("hanoi")
            || normalized.Contains("da nang")
            || normalized.Contains("danang");
    }

    private static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;

        var normalizedString = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();

        foreach (var c in normalizedString)
        {
            var unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(c);
            if (unicodeCategory != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(c);
            }
        }

        return sb.ToString()
            .Normalize(NormalizationForm.FormC)
            .Replace("đ", "d")
            .Replace("Đ", "d")
            .ToLowerInvariant()
            .Trim();
    }
}
