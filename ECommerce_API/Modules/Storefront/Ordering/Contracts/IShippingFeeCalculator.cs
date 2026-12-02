namespace ECommerce_API.Modules.Ordering.Contracts;

public sealed record ShippingFeeResult(
    long FeeMinor,
    bool IsFreeShipping,
    string TierName,
    string EstimatedDelivery
);

public interface IShippingFeeCalculator
{
    ShippingFeeResult CalculateShippingFee(string? city, string? state = null, long subtotalMinor = 0, int totalQuantity = 1);
}
