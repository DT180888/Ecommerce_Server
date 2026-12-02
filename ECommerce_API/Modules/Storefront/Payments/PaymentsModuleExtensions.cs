using ECommerce_API.Modules.Payments.Contracts;
using ECommerce_API.Modules.Payments.Gateways;
using ECommerce_API.Modules.Payments.Services;
using ECommerce_Application.Common.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce_API.Modules.Payments;

public static class PaymentsModuleExtensions
{
    public static IServiceCollection AddPaymentsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<SePayOptions>(configuration.GetSection("SePay"));
        services.AddScoped<IPaymentGateway, SePayGateway>();
        services.AddScoped<IPaymentModule, PaymentModuleService>();
        return services;
    }
}
