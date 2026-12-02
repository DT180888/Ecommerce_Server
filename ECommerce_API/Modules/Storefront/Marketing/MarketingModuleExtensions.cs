using ECommerce_API.Modules.Marketing.Contracts;
using ECommerce_API.Modules.Marketing.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce_API.Modules.Marketing;

public static class MarketingModuleExtensions
{
    public static IServiceCollection AddMarketingModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IMarketingModule, MarketingModuleService>();
        return services;
    }
}
