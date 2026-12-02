using ECommerce_Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Storefront.Contracts;

/// <summary>
/// Dedicated database context interface for Storefront & Commerce Macro-Module.
/// Provides isolated access to the ecom.* schema.
/// </summary>
public interface IStorefrontDbContext
{
    DbSet<Product> Products { get; }
    DbSet<ProductSku> ProductSkus { get; }
    DbSet<AttributeDefinition> AttributeDefinitions { get; }
    DbSet<Brand> Brands { get; }
    DbSet<Cart> Carts { get; }
    DbSet<CartItem> CartItems { get; }
    DbSet<Category> Categories { get; }
    DbSet<Coupon> Coupons { get; }
    DbSet<ECommerce_Domain.Entities.Inventory> Inventories { get; }
    DbSet<Order> Orders { get; }
    DbSet<OrderItem> OrderItems { get; }
    DbSet<Payment> Payments { get; }
    DbSet<ProductAttributeValue> ProductAttributeValues { get; }
    DbSet<ProductImage> ProductImages { get; }
    DbSet<ProductReview> ProductReviews { get; }
    DbSet<Promotion> Promotions { get; }
    DbSet<Shipment> Shipments { get; }
    DbSet<SkuOptionValue> SkuOptionValues { get; }
    DbSet<UserAddress> UserAddresses { get; }
    DbSet<UserProfile> UserProfiles { get; }
    DbSet<ProductCategory> ProductCategories { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<PromotionProduct> PromotionProducts { get; }
    DbSet<PromotionCategory> PromotionCategories { get; }
    DbSet<OrderPromotion> OrderPromotions { get; }
    DbSet<CouponRedemption> CouponRedemptions { get; }
    DbSet<HeroSlide> HeroSlides { get; }
    DbSet<Collection> Collections { get; }
    DbSet<ProductCollection> ProductCollections { get; }
    DbSet<PromotionCollection> PromotionCollections { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
