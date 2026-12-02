using ECommerce_API.Modules.Inventory.Contracts;
using ECommerce_API.Modules.Inventory.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce_API.Modules.Inventory;

public static class InventoryModuleExtensions
{
    public static IServiceCollection AddInventoryModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IInventoryModule, InventoryModuleService>();
        return services;
    }
}
