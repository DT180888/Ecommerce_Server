using ECommerce_API.Modules.Identity.Contracts;
using ECommerce_API.Modules.Identity.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce_API.Modules.Identity;

public static class IdentityModuleExtensions
{
    public static IServiceCollection AddIdentityModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IIdentityModule, IdentityModuleService>();
        return services;
    }
}
