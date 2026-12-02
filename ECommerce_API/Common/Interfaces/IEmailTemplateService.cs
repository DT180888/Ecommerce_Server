using ECommerce_Domain.Entities;

namespace ECommerce_Application.Common.Interfaces
{
    public interface IEmailTemplateService
    {
        string BuildOrderConfirmationHtml(Order order);
        string BuildOrderPaymentSuccessHtml(Order order);
        string BuildOrderStatusUpdateHtml(Order order, string statusTitle, string statusDescription, string? note = null);
    }
}
