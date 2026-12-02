using ECommerce_API.Modules.Crm.Contracts;
using ECommerce_API.Modules.Crm.Services;
using ECommerce_API.Modules.Crm.Workers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce_API.Modules.Crm;

public static class CrmModuleExtensions
{
    public static IServiceCollection AddCrmModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<ICrmModule, CrmModuleService>();

        // Register CRM Background Workers
        services.AddHostedService<AbandonedCartRecoveryWorker>();
        services.AddHostedService<RfmAndAutomationWorker>();

        return services;
    }
}

