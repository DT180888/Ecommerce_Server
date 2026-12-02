using System.Collections.Generic;
using System.Threading.Tasks;

namespace ECommerce_Application.Common.Interfaces;

public interface IPaymentGateway
{
    // T?o URL thanh toán
    Task<string> CreatePaymentUrlAsync(long orderId, long amountMinor, string returnUrl);

    // (Tùy ch?n) X? lý Callback - V?i Mock don gi?n ta có th? chua c?n dùng cái này ngay
    // nhung c? gi? d? dúng chu?n Clean Architecture
    Task<(bool IsSuccess, string? ProviderRef, string? Message)> ProcessCallbackAsync(Dictionary<string, string> data);
}
