using ECommerce_API.Common.Extensions;
using ECommerce_API.Modules.Payments.Contracts;
using ECommerce_Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Payments.Services;

[RegisterScoped]
public class PaymentModuleService(
    IApplicationDbContext db,
    IPaymentGateway paymentGateway
) : IPaymentModule
{
    public async Task<string> CreatePaymentUrlAsync(long orderId, long amountMinor, string returnUrl, CancellationToken ct = default)
    {
        return await paymentGateway.CreatePaymentUrlAsync(orderId, amountMinor, returnUrl);
    }

    public async Task<PaymentDto?> GetPaymentByOrderIdAsync(long orderId, CancellationToken ct = default)
    {
        var payment = await db.Payments
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.OrderId == orderId, ct);

        if (payment == null) return null;

        return new PaymentDto(
            payment.PaymentId,
            payment.OrderId,
            payment.Provider,
            payment.ProviderRef,
            payment.AmountMinor,
            payment.Status,
            payment.PaidAt
        );
    }
}
