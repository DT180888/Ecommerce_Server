using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Payments.Contracts;

public sealed record PaymentDto(
    long PaymentId,
    long OrderId,
    string Provider,
    string? ProviderRef,
    long AmountMinor,
    byte Status,
    System.DateTime? PaidAt
);

public interface IPaymentModule
{
    Task<string> CreatePaymentUrlAsync(long orderId, long amountMinor, string returnUrl, CancellationToken ct = default);
    Task<PaymentDto?> GetPaymentByOrderIdAsync(long orderId, CancellationToken ct = default);
}
