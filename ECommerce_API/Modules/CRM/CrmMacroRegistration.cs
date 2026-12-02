using ECommerce_API.Modules.Crm;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce_API.Modules;

public static class CrmMacroRegistration
{
    /// <summary>
    /// Registers the CRM & Operations Macro-Module:
    /// Customer 360, RFM Analytics, Tickets CSKH, Loyalty Points, Abandoned Cart Automation, POS Operations.
    /// Ready for standalone extraction as a dedicated microservice.
    /// </summary>
    public static IServiceCollection AddCrmMacroModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddCrmModule(configuration);
        return services;
    }
}

