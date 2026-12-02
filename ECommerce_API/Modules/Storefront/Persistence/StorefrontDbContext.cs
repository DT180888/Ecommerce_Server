using ECommerce_Application.Common.Interfaces;
using ECommerce_API.Modules.Storefront.Contracts;
using ECommerce_Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Storefront.Persistence
{
    /// <summary>
    /// StorefrontDbContext: DbContext riêng biệt cho Storefront & Commerce Macro-Module.
    /// Quản lý toàn bộ dữ liệu thương mại (schema 'ecom') và bảng Identity (schema 'ecom').
    /// </summary>
    public class StorefrontDbContext : IdentityDbContext<IdentityUser, IdentityRole, string>, IStorefrontDbContext, IApplicationDbContext
    {
        public StorefrontDbContext(DbContextOptions<StorefrontDbContext> options)
            : base(options)
        {
        }

        // ==========================================
        // Storefront Core & Commerce Entities (schema 'ecom')
        // ==========================================
        public DbSet<Product> Products => Set<Product>();
        public DbSet<ProductSku> ProductSkus => Set<ProductSku>();
        public DbSet<AttributeDefinition> AttributeDefinitions => Set<AttributeDefinition>();
        public DbSet<Brand> Brands => Set<Brand>();
        public DbSet<Cart> Carts => Set<Cart>();
        public DbSet<CartItem> CartItems => Set<CartItem>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Coupon> Coupons => Set<Coupon>();
        public DbSet<ECommerce_Domain.Entities.Inventory> Inventories => Set<ECommerce_Domain.Entities.Inventory>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();
        public DbSet<Payment> Payments => Set<Payment>();
        public DbSet<ProductAttributeValue> ProductAttributeValues => Set<ProductAttributeValue>();
        public DbSet<ProductImage> ProductImages => Set<ProductImage>();
        public DbSet<ProductReview> ProductReviews => Set<ProductReview>();
        public DbSet<Promotion> Promotions => Set<Promotion>();
        public DbSet<Shipment> Shipments => Set<Shipment>();
        public DbSet<SkuOptionValue> SkuOptionValues => Set<SkuOptionValue>();
        public DbSet<UserAddress> UserAddresses => Set<UserAddress>();
        public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
        public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
        public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
        public DbSet<PromotionProduct> PromotionProducts => Set<PromotionProduct>();
        public DbSet<PromotionCategory> PromotionCategories => Set<PromotionCategory>();
        public DbSet<OrderPromotion> OrderPromotions => Set<OrderPromotion>();
        public DbSet<CouponRedemption> CouponRedemptions => Set<CouponRedemption>();

        // UI & Collections
        public DbSet<HeroSlide> HeroSlides => Set<HeroSlide>();
        public DbSet<Collection> Collections => Set<Collection>();
        public DbSet<ProductCollection> ProductCollections => Set<ProductCollection>();
        public DbSet<PromotionCollection> PromotionCollections => Set<PromotionCollection>();

        // ==========================================
        // CRM Entities (schema 'crm') for IApplicationDbContext backward compatibility
        // ==========================================
        public DbSet<CustomerNote> CustomerNotes => Set<CustomerNote>();
        public DbSet<CustomerTag> CustomerTags => Set<CustomerTag>();
        public DbSet<UserCustomerTag> UserCustomerTags => Set<UserCustomerTag>();
        public DbSet<CartRecoveryLog> CartRecoveryLogs => Set<CartRecoveryLog>();
        public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
        public DbSet<TicketMessage> TicketMessages => Set<TicketMessage>();
        public DbSet<RmaRequest> RmaRequests => Set<RmaRequest>();
        public DbSet<UserLoyaltyProfile> UserLoyaltyProfiles => Set<UserLoyaltyProfile>();
        public DbSet<LoyaltyPointLedger> LoyaltyPointLedgers => Set<LoyaltyPointLedger>();
        public DbSet<CustomerRfmScore> CustomerRfmScores => Set<CustomerRfmScore>();
        public DbSet<AutomationTrigger> AutomationTriggers => Set<AutomationTrigger>();
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<CustomerActivity> CustomerActivities => Set<CustomerActivity>();

        protected override void OnModelCreating(ModelBuilder b)
        {
            base.OnModelCreating(b);

            // 1. Schema mặc định duy nhất cho toàn bộ Storefront là 'ecom'
            b.HasDefaultSchema("ecom");

            // 2. Đồng nhất toàn bộ bảng Identity sang schema 'ecom' (loại bỏ phân mảnh dbo)
            b.Entity<IdentityUser>().ToTable("AspNetUsers", "ecom");
            b.Entity<IdentityRole>().ToTable("AspNetRoles", "ecom");
            b.Entity<IdentityUserRole<string>>().ToTable("AspNetUserRoles", "ecom");
            b.Entity<IdentityUserClaim<string>>().ToTable("AspNetUserClaims", "ecom");
            b.Entity<IdentityRoleClaim<string>>().ToTable("AspNetRoleClaims", "ecom");
            b.Entity<IdentityUserLogin<string>>().ToTable("AspNetUserLogins", "ecom");
            b.Entity<IdentityUserToken<string>>().ToTable("AspNetUserTokens", "ecom");

            // 3. RefreshToken (nằm ở ecom, liên kết AspNetUsers ở ecom)
            b.Entity<RefreshToken>(e =>
            {
                e.ToTable("RefreshTokens", "ecom");
                e.HasKey(x => x.Id);
                e.HasIndex(x => x.TokenHash).IsUnique();
                e.Property(x => x.TokenHash).IsRequired();
                e.Property(x => x.UserId).HasMaxLength(450);

                e.HasOne<IdentityUser>()
                 .WithMany()
                 .HasForeignKey(x => x.UserId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            // 4. Value Converter chuẩn hóa UTC DateTime
            var dateTimeConverter = new ValueConverter<DateTime, DateTime>(
                v => v,
                v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

            var nullableDateTimeConverter = new ValueConverter<DateTime?, DateTime?>(
                v => v,
                v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);

            foreach (var entityType in b.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties())
                {
                    if (property.ClrType == typeof(DateTime))
                    {
                        property.SetValueConverter(dateTimeConverter);
                    }
                    else if (property.ClrType == typeof(DateTime?))
                    {
                        property.SetValueConverter(nullableDateTimeConverter);
                    }
                }
            }

            // 5. Áp dụng tất cả Fluent Configurations từ Assembly
            b.ApplyConfigurationsFromAssembly(typeof(StorefrontDbContext).Assembly);
        }
    }
}

namespace ECommerce_Infrastructure.Persistence
{
    /// <summary>
    /// Backward-compatibility alias for AppDbContext -> StorefrontDbContext.
    /// </summary>
    [Obsolete("AppDbContext has been moved and renamed to StorefrontDbContext in ECommerce_API.Modules.Storefront.Persistence.")]
    public class AppDbContext : ECommerce_API.Modules.Storefront.Persistence.StorefrontDbContext
    {
        public AppDbContext(DbContextOptions<ECommerce_API.Modules.Storefront.Persistence.StorefrontDbContext> options)
            : base(options)
        {
        }
    }
}
