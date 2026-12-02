using ECommerce_API.Modules.Catalog.Contracts;
using ECommerce_API.Modules.Catalog.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce_API.Modules.Catalog;

public static class CatalogModuleExtensions
{
    public static IServiceCollection AddCatalogModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<ICatalogModule, CatalogModuleService>();
        return services;
    }
}
