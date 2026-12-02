using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ECommerce_Domain.Entities; // TEMP dependency until entities are moved to Domain


namespace ECommerce_Application.Common.Interfaces
{
    public interface IApplicationDbContext
    {
        DbSet<Brand> Brands { get; }
        DbSet<Category> Categories { get; }
        DbSet<ProductCategory> ProductCategories { get; }
        DbSet<Product> Products { get; }
        DbSet<ProductImage> ProductImages { get; }
        DbSet<Inventory> Inventories { get; }
        DbSet<ProductAttributeValue> ProductAttributeValues { get; }
        DbSet<AttributeDefinition> AttributeDefinitions { get; }
        DbSet<RefreshToken> RefreshTokens { get; }
        DbSet<ProductSku> ProductSkus { get; }
        DbSet<Cart> Carts { get; }
        DbSet<CartItem> CartItems { get; }
        DbSet<SkuOptionValue> SkuOptionValues { get; }
        DbSet<UserAddress> UserAddresses { get; }
        DbSet<Order> Orders { get; }
        DbSet<OrderItem> OrderItems { get; }
        DbSet<Shipment> Shipments { get; }
        DbSet<Payment> Payments { get; }
        DbSet<UserProfile> UserProfiles { get; }

        DbSet<Promotion> Promotions { get; }
        DbSet<Coupon> Coupons { get; }
        DbSet<PromotionCategory> PromotionCategories { get; }
        DbSet<PromotionProduct> PromotionProducts { get; }
        DbSet<OrderPromotion> OrderPromotions { get; }
        DbSet<CouponRedemption> CouponRedemptions { get; }

        DbSet<HeroSlide> HeroSlides { get; }
        DbSet<Collection> Collections { get; }
        DbSet<ProductCollection> ProductCollections { get; }
        DbSet<PromotionCollection> PromotionCollections { get; }

        DbSet<ProductReview> ProductReviews { get; }

        // CRM Phase 1
        DbSet<CustomerNote> CustomerNotes { get; }
        DbSet<CustomerTag> CustomerTags { get; }
        DbSet<UserCustomerTag> UserCustomerTags { get; }
        DbSet<CartRecoveryLog> CartRecoveryLogs { get; }

        // CRM Phase 2: Tickets & RMA, Loyalty & Points
        DbSet<SupportTicket> SupportTickets { get; }
        DbSet<TicketMessage> TicketMessages { get; }
        DbSet<RmaRequest> RmaRequests { get; }
        DbSet<UserLoyaltyProfile> UserLoyaltyProfiles { get; }
        DbSet<LoyaltyPointLedger> LoyaltyPointLedgers { get; }

        // CRM Phase 3: RFM Segmentation & Automation Triggers
        DbSet<CustomerRfmScore> CustomerRfmScores { get; }
        DbSet<AutomationTrigger> AutomationTriggers { get; }

        // CRM Enterprise
        DbSet<Customer> Customers { get; }
        DbSet<CustomerActivity> CustomerActivities { get; }

        Task<int> SaveChangesAsync(CancellationToken cancellationToken);
    }
}
