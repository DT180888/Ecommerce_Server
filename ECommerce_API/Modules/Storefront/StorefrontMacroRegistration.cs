using ECommerce_API.Modules.Catalog;
using ECommerce_API.Modules.Identity;
using ECommerce_API.Modules.Inventory;
using ECommerce_API.Modules.Marketing;
using ECommerce_API.Modules.Ordering;
using ECommerce_API.Modules.Payments;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce_API.Modules;

public static class StorefrontMacroRegistration
{
    /// <summary>
    /// Registers the Storefront & Commerce Macro-Modules:
    /// Catalog Browsing, Customer Inventory, Ordering & Checkout, Marketing & Promotions, Payment Gateways, Customer Identity.
    /// </summary>
    public static IServiceCollection AddStorefrontMacroModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddCatalogModule(configuration);
        services.AddInventoryModule(configuration);
        services.AddOrderingModule(configuration);
        services.AddMarketingModule(configuration);
        services.AddPaymentsModule(configuration);
        services.AddIdentityModule(configuration);

        return services;
    }
}

