using ECommerce_API.Modules.Ordering.Contracts;
using ECommerce_API.Modules.Ordering.Services;
using ECommerce_API.Modules.Ordering.Workers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce_API.Modules.Ordering;

public static class OrderingModuleExtensions
{
    public static IServiceCollection AddOrderingModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ShippingOptions>(configuration.GetSection("Shipping"));
        services.AddScoped<IOrderingModule, OrderingModuleService>();
        services.AddScoped<IShippingFeeCalculator, ShippingFeeCalculator>();

        // Ordering Domain Workers
        services.AddHostedService<ExpiredOrderCleanupService>();

        return services;
    }
}
