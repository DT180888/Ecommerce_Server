namespace ECommerce_API.Modules.Ordering.Services;

public sealed class ShippingOptions
{
    public long FreeShippingThresholdMinor { get; set; } = 500000;
    public long InnerCityFeeMinor { get; set; } = 20000;
    public long OuterProvinceFeeMinor { get; set; } = 35000;
    public long DefaultFeeMinor { get; set; } = 30000;
}
