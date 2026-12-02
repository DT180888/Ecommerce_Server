namespace ECommerce_API.Modules.Payments.Gateways;

public class SePayOptions
{
    public string Bank { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public string? ApiKey { get; set; }
}
