using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ECommerce_Domain.Entities;
using ECommerce_Domain.Enums;
using ECommerce_API.Modules.Storefront.Persistence;
using ECommerce_API.Modules.Crm.Features.Loyalty;
using ECommerce_API.Modules.Crm.Features.Rfm;

namespace ECommerce_Infrastructure.Identity
{
    public static class CrmSeeder
    {
        public static async Task SeedCrmDataAsync(
            StorefrontDbContext db,
            UserManager<IdentityUser> userMgr,
            RoleManager<IdentityRole> roleMgr)
        {
            Console.WriteLine(">> [CRM Seeder] Starting Enterprise CRM data seeding...");

            // 1. Categories
            var categories = await SeedCategoriesAsync(db);

            // 2. Brands
            var brands = await SeedBrandsAsync(db);

            // 3. Products, SKUs & Inventory
            var skus = await SeedProductsAndSkusAsync(db, categories, brands);

            // 4. Customer Tags
            var tags = await SeedCustomerTagsAsync(db);

            // 5. Automation Triggers
            await SeedAutomationTriggersAsync(db);

            // 6. Customers, Profiles, Addresses, and Tags
            var customerUsers = await SeedCustomersAsync(db, userMgr, tags);

            // 7. Orders, Items, Payments, Shipments & Loyalty Points
            await SeedOrdersAndLoyaltyAsync(db, customerUsers, skus);

            // 8. Customer Notes
            await SeedCustomerNotesAsync(db, customerUsers);

            // 9. Support Tickets & Messages
            await SeedSupportTicketsAsync(db, customerUsers);

            // 10. Abandoned Carts
            await SeedAbandonedCartsAsync(db, customerUsers, skus);

            // 11. Recalculate RFM Segments
            Console.WriteLine(">> [CRM Seeder] Calculating RFM scores...");
            var scoredCount = await RfmCalculationEngine.RecalculateAllAsync(db);
            Console.WriteLine($">> [CRM Seeder] Calculated RFM scores for {scoredCount} customers!");

            // 12. Synchronize Enterprise Customers & Link Foreign Keys
            await SyncEnterpriseCustomersAsync(db);

            // 13. Generate Centralized Customer Activity Stream (Timeline)
            await SeedCustomerActivitiesAsync(db);

            Console.WriteLine(">> [CRM Seeder] Enterprise CRM database seeding complete!");
        }

        private static async Task<Dictionary<string, Category>> SeedCategoriesAsync(StorefrontDbContext db)
        {
            var requiredCategories = new[]
            {
                new { Name = "Áo thun", Slug = "ao-thun" },
                new { Name = "Áo sơ mi", Slug = "ao-so-mi" },
                new { Name = "Quần Jeans", Slug = "quan-jeans" },
                new { Name = "Giày Sneaker", Slug = "giay-sneaker" },
            };

            var existing = await db.Categories.IgnoreQueryFilters().ToListAsync();
            var dict = new Dictionary<string, Category>(StringComparer.OrdinalIgnoreCase);
            foreach (var ex in existing)
            {
                dict[ex.Slug] = ex;
            }

            foreach (var req in requiredCategories)
            {
                var found = existing.FirstOrDefault(x =>
                    string.Equals(x.Slug, req.Slug, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(x.Name, req.Name, StringComparison.OrdinalIgnoreCase));

                if (found is not null)
                {
                    if (found.IsDeleted) found.IsDeleted = false;
                    dict[req.Slug] = found;
                }
                else
                {
                    var cat = new Category
                    {
                        Name = req.Name,
                        Slug = req.Slug,
                        IsFeatured = true,
                        CreatedAt = DateTime.UtcNow,
                    };
                    db.Categories.Add(cat);
                    existing.Add(cat);
                    dict[req.Slug] = cat;
                }
            }

            await db.SaveChangesAsync();
            return dict;
        }

        private static async Task<Dictionary<string, Brand>> SeedBrandsAsync(StorefrontDbContext db)
        {
            var brandList = new[]
            {
                new Brand { Name = "Nike", Slug = "nike" },
                new Brand { Name = "Adidas", Slug = "adidas" },
                new Brand { Name = "Puma", Slug = "puma" },
                new Brand { Name = "New Balance", Slug = "new-balance" },
                new Brand { Name = "Converse", Slug = "converse" },
            };

            var existing = await db.Brands.IgnoreQueryFilters().ToListAsync();
            var dict = new Dictionary<string, Brand>(StringComparer.OrdinalIgnoreCase);
            foreach (var ex in existing)
            {
                dict[ex.Slug] = ex;
            }

            foreach (var b in brandList)
            {
                var found = existing.FirstOrDefault(x =>
                    string.Equals(x.Slug, b.Slug, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(x.Name, b.Name, StringComparison.OrdinalIgnoreCase));

                if (found is not null)
                {
                    if (found.IsDeleted) found.IsDeleted = false;
                    dict[b.Slug] = found;
                }
                else
                {
                    db.Brands.Add(b);
                    existing.Add(b);
                    dict[b.Slug] = b;
                }
            }

            await db.SaveChangesAsync();
            return dict;
        }

        private static async Task<List<ProductSku>> SeedProductsAndSkusAsync(
            StorefrontDbContext db,
            Dictionary<string, Category> categories,
            Dictionary<string, Brand> brands)
        {
            var existingSkus = await db.ProductSkus.Include(s => s.Product).ToListAsync();
            if (existingSkus.Count >= 10)
            {
                return existingSkus;
            }

            var nike = brands["nike"];
            var adidas = brands["adidas"];
            var puma = brands["puma"];
            var nb = brands["new-balance"];

            var catTshirt = categories["ao-thun"];
            var catShirt = categories["ao-so-mi"];
            var catJeans = categories["quan-jeans"];
            var catShoes = categories["giay-sneaker"];

            var productsData = new[]
            {
                new
                {
                    Name = "Áo Thun Nike Club Fleece Classic",
                    Slug = "ao-thun-nike-club-fleece",
                    Description = "Áo thun cotton thoáng mát phong cách thể thao năng động chính hãng Nike.",
                    Brand = nike,
                    Category = catTshirt,
                    Skus = new[]
                    {
                        new { Code = "NIKE-TSHIRT-BLK-M", Price = 650_000L, Stock = 80 },
                        new { Code = "NIKE-TSHIRT-BLK-L", Price = 650_000L, Stock = 65 },
                        new { Code = "NIKE-TSHIRT-WHT-M", Price = 650_000L, Stock = 50 },
                    }
                },
                new
                {
                    Name = "Quần Jeans Slim Fit Levi's 511",
                    Slug = "quan-jeans-slim-fit-levis-511",
                    Description = "Quần Jeans phong dáng ôm vừa vặn, chất liệu co giãn cao cấp tôn dáng.",
                    Brand = puma,
                    Category = catJeans,
                    Skus = new[]
                    {
                        new { Code = "LEVIS-511-BLU-30", Price = 1_250_000L, Stock = 40 },
                        new { Code = "LEVIS-511-BLU-32", Price = 1_250_000L, Stock = 35 },
                    }
                },
                new
                {
                    Name = "Giày Thể Thao Nike Air Force 1 '07",
                    Slug = "giay-the-thao-nike-air-force-1-07",
                    Description = "Huyền thoại bóng rổ và phong cách đường phố trường tồn cùng thời gian.",
                    Brand = nike,
                    Category = catShoes,
                    Skus = new[]
                    {
                        new { Code = "NIKE-AF1-WHT-40", Price = 2_890_000L, Stock = 25 },
                        new { Code = "NIKE-AF1-WHT-41", Price = 2_890_000L, Stock = 30 },
                        new { Code = "NIKE-AF1-WHT-42", Price = 2_890_000L, Stock = 20 },
                    }
                },
                new
                {
                    Name = "Giày Adidas Ultraboost Light 23",
                    Slug = "giay-adidas-ultraboost-light-23",
                    Description = "Đệm Boost nhẹ nhất lịch sử, hoàn trả năng lượng tối đa cho từng bước chạy.",
                    Brand = adidas,
                    Category = catShoes,
                    Skus = new[]
                    {
                        new { Code = "ADI-UB23-BLK-41", Price = 3_500_000L, Stock = 20 },
                        new { Code = "ADI-UB23-BLK-42", Price = 3_500_000L, Stock = 25 },
                    }
                },
                new
                {
                    Name = "Áo Sơ Mi Oxford Dài Tay Aristino",
                    Slug = "ao-so-mi-oxford-dai-tay-aristino",
                    Description = "Chất vải dệt Oxford cao cấp mềm mịn, chống nhăn, phù hợp công sở.",
                    Brand = puma,
                    Category = catShirt,
                    Skus = new[]
                    {
                        new { Code = "ARI-OXF-WHT-M", Price = 850_000L, Stock = 45 },
                        new { Code = "ARI-OXF-BLU-L", Price = 850_000L, Stock = 35 },
                    }
                },
                new
                {
                    Name = "Giày New Balance 574 Core Grey",
                    Slug = "giay-new-balance-574-core-grey",
                    Description = "Mẫu giày retro biểu tượng đậm chất cổ điển với đế êm ENCAP.",
                    Brand = nb,
                    Category = catShoes,
                    Skus = new[]
                    {
                        new { Code = "NB-574-GRY-41", Price = 2_450_000L, Stock = 30 },
                        new { Code = "NB-574-GRY-42", Price = 2_450_000L, Stock = 25 },
                    }
                },
                new
                {
                    Name = "Áo Khoác Gió Thể Thao Adidas Tiro",
                    Slug = "ao-khoac-gio-the-thao-adidas-tiro",
                    Description = "Chống nước nhẹ, cản gió tối ưu với thiết kế 3 sọc đặc trưng Adidas.",
                    Brand = adidas,
                    Category = catTshirt,
                    Skus = new[]
                    {
                        new { Code = "ADI-TIRO-BLK-L", Price = 1_490_000L, Stock = 30 },
                        new { Code = "ADI-TIRO-NVY-XL", Price = 1_490_000L, Stock = 20 },
                    }
                },
                new
                {
                    Name = "Quần Kaki Chino Co Giãn 4 Chiều",
                    Slug = "quan-kaki-chino-co-gian-4-chieu",
                    Description = "Phom dáng trẻ trung, co giãn dễ chịu suốt ngày dài làm việc và gặp gỡ.",
                    Brand = nike,
                    Category = catJeans,
                    Skus = new[]
                    {
                        new { Code = "CHINO-BEI-31", Price = 790_000L, Stock = 40 },
                        new { Code = "CHINO-BLK-32", Price = 790_000L, Stock = 35 },
                    }
                }
            };

            foreach (var pData in productsData)
            {
                var existingProd = await db.Products
                    .Include(p => p.ProductSkus)
                    .FirstOrDefaultAsync(p => p.Slug == pData.Slug);

                if (existingProd is null)
                {
                    var product = new Product
                    {
                        Name = pData.Name,
                        Slug = pData.Slug,
                        Description = pData.Description,
                        BrandId = pData.Brand.BrandId,
                        Status = 1, // Active
                        CreatedAt = DateTime.UtcNow.AddDays(-120),
                        UpdatedAt = DateTime.UtcNow,
                    };
                    db.Products.Add(product);
                    await db.SaveChangesAsync();

                    // Map category
                    db.ProductCategories.Add(new ProductCategory
                    {
                        ProductId = product.ProductID,
                        CategoryId = pData.Category.CategoryId
                    });

                    // Add SKUs
                    foreach (var s in pData.Skus)
                    {
                        var sku = new ProductSku
                        {
                            ProductId = product.ProductID,
                            SkuCode = s.Code,
                            PriceMinor = s.Price,
                            IsActive = true
                        };
                        db.ProductSkus.Add(sku);
                        await db.SaveChangesAsync();

                        // Add Inventory
                        db.Inventories.Add(new Inventory
                        {
                            SkuId = sku.Id,
                            QuantityOnHand = s.Stock,
                            QuantityReserved = 0,
                            ReorderPoint = 10,
                            UpdatedAt = DateTime.UtcNow
                        });
                    }
                    await db.SaveChangesAsync();
                }
            }

            return await db.ProductSkus.Include(s => s.Product).ToListAsync();
        }

        private static async Task<Dictionary<string, CustomerTag>> SeedCustomerTagsAsync(StorefrontDbContext db)
        {
            var tagDefs = new[]
            {
                new { Name = "VIP Kim Cương", Color = "#7C3AED", Desc = "Chi tiêu trên 20 triệu/năm" },
                new { Name = "Khách Thân Thiết", Color = "#2563EB", Desc = "Mua sắm thường xuyên hàng tháng" },
                new { Name = "Khách Tiềm Năng", Color = "#059669", Desc = "Đơn hàng giá trị cao mới tham gia" },
                new { Name = "Săn Giảm Giá", Color = "#EA580C", Desc = "Thường xuyên áp dụng voucher ưu đãi" },
                new { Name = "Cần Chăm Sóc", Color = "#D97706", Desc = "Hơn 60 ngày chưa phát sinh đơn mới" },
                new { Name = "Có Nguy Cơ Rời Bỏ", Color = "#DC2626", Desc = "Hơn 150 ngày chưa quay lại cửa hàng" },
            };

            var existingTags = await db.CustomerTags.ToListAsync();
            var dict = existingTags.ToDictionary(t => t.Name, t => t);

            foreach (var td in tagDefs)
            {
                if (!dict.ContainsKey(td.Name))
                {
                    var tag = new CustomerTag
                    {
                        Name = td.Name,
                        ColorHex = td.Color,
                        Description = td.Desc
                    };
                    db.CustomerTags.Add(tag);
                    dict[td.Name] = tag;
                }
            }

            await db.SaveChangesAsync();
            return dict;
        }

        private static async Task SeedAutomationTriggersAsync(StorefrontDbContext db)
        {
            if (await db.AutomationTriggers.AnyAsync()) return;

            db.AutomationTriggers.AddRange(
                new AutomationTrigger
                {
                    TriggerName = "Gửi lời chúc & Quà tặng sinh nhật",
                    EventType = "Birthday",
                    Channel = "Email",
                    CouponCodeTemplate = "HPBD-50K",
                    TemplateContent = "Chúc mừng sinh nhật quý khách! Cửa hàng xin gửi tặng bạn voucher 50.000 đ áp dụng cho mọi đơn hàng trong tháng này.",
                    IsEnabled = true,
                    UpdatedAt = DateTime.UtcNow
                },
                new AutomationTrigger
                {
                    TriggerName = "Kích hoạt khách hàng ngủ đông (>90 ngày)",
                    EventType = "DormantCustomer",
                    Channel = "Email",
                    CouponCodeTemplate = "COMEBACK-100K",
                    TemplateContent = "Chúng tôi rất nhớ bạn! Nhận ngay ưu đãi giảm 100.000 đ khi quay trở lại mua sắm tuần này.",
                    IsEnabled = true,
                    UpdatedAt = DateTime.UtcNow
                },
                new AutomationTrigger
                {
                    TriggerName = "Chúc mừng thăng hạng thành viên VIP",
                    EventType = "TierUpgrade",
                    Channel = "Email",
                    CouponCodeTemplate = "VIP-THANKS",
                    TemplateContent = "Chúc mừng quý khách đã chính thức đạt hạng VIP! Trải nghiệm đặc quyền nhân đôi điểm thưởng và miễn phí vận chuyển.",
                    IsEnabled = true,
                    UpdatedAt = DateTime.UtcNow
                },
                new AutomationTrigger
                {
                    TriggerName = "Tri ân đơn hàng đầu tiên hoàn tất",
                    EventType = "FirstOrderThankYou",
                    Channel = "Email",
                    CouponCodeTemplate = "NEXTORDER-10P",
                    TemplateContent = "Cảm ơn bạn đã tin tưởng đặt đơn hàng đầu tiên! Tặng bạn mã giảm 10% cho đơn hàng tiếp theo.",
                    IsEnabled = true,
                    UpdatedAt = DateTime.UtcNow
                }
            );

            await db.SaveChangesAsync();
        }

        public record CustomerSeedInfo(
            string Email,
            string FullName,
            string Phone,
            string City,
            string AddressLine,
            string PrimaryTag,
            string TargetRfm,
            int OrdersCount,
            int RecentDaysOffset,
            long ApproxTotalSpend
        );

        private static readonly CustomerSeedInfo[] CustomersList = new[]
        {
            // 1. Champions (R=5, F=4-5, M=5, Recent: 3-10 days ago, Orders: 8-10, Spend: 20-30M)
            new CustomerSeedInfo("nguyen.van.an@gmail.com", "Nguyễn Văn An", "0901234501", "Hồ Chí Minh", "124 Lê Lợi, Phường Bến Thành, Quận 1", "VIP Kim Cương", "Champions", 10, 4, 26_000_000L),
            new CustomerSeedInfo("tran.thi.bich@gmail.com", "Trần Thị Bích", "0912345602", "Hà Nội", "45 Tràng Tiền, Hoàn Kiếm", "VIP Kim Cương", "Champions", 9, 8, 24_500_000L),
            new CustomerSeedInfo("lam.quynh.nga@gmail.com", "Lâm Quỳnh Nga", "0908123420", "Hồ Chí Minh", "88 Nguyễn Du, Quận 1", "VIP Kim Cương", "Champions", 8, 6, 21_800_000L),

            // 2. Loyal (R=4-5, F=3-4, M=3-4, Recent: 12-25 days ago, Orders: 5-6, Spend: 10-16M)
            new CustomerSeedInfo("le.hoang.nam@gmail.com", "Lê Hoàng Nam", "0923456703", "Đà Nẵng", "76 Bạch Đằng, Hải Châu", "Khách Thân Thiết", "Loyal", 6, 15, 14_200_000L),
            new CustomerSeedInfo("pham.minh.duc@gmail.com", "Phạm Minh Đức", "0934567804", "Hải Phòng", "12 Cầu Đất, Ngô Quyền", "Khách Thân Thiết", "Loyal", 5, 20, 11_500_000L),
            new CustomerSeedInfo("doan.minh.tri@gmail.com", "Đoàn Minh Trí", "0972890117", "Huế", "34 Hùng Vương, Phú Nhuận", "Khách Thân Thiết", "Loyal", 4, 25, 9_800_000L),

            // 3. Potential Loyalists (R=4-5, F=2, M=3-4, Recent: 10-20 days ago, Orders: 2, Spend: 5-8M)
            new CustomerSeedInfo("hoang.thao.my@gmail.com", "Hoàng Thảo My", "0945678905", "Cần Thơ", "89 Ninh Kiều, Tân An", "Khách Tiềm Năng", "Potential", 2, 12, 6_390_000L),
            new CustomerSeedInfo("vu.dinh.khoi@gmail.com", "Vũ Đình Khôi", "0956789006", "Hồ Chí Minh", "230 Hai Bà Trưng, Quận 3", "Khách Tiềm Năng", "Potential", 2, 18, 5_980_000L),
            new CustomerSeedInfo("luong.thu.trang@gmail.com", "Lương Thu Trang", "0981901218", "Hồ Chí Minh", "15 Cô Bắc, Quận 1", "Khách Tiềm Năng", "Potential", 2, 10, 7_000_000L),

            // 4. New Customers (R=5, F=1, M=2-3, Recent: 2-7 days ago, Orders: 1, Spend: 1.5-3.5M)
            new CustomerSeedInfo("nguyen.mai.anh@gmail.com", "Nguyễn Mai Anh", "0967890107", "Hà Nội", "102 Kim Mã, Ba Đình", "Khách Tiềm Năng", "NewCustomers", 1, 2, 2_890_000L),
            new CustomerSeedInfo("dang.tuan.kiet@gmail.com", "Đặng Tuấn Kiệt", "0978901208", "Bình Dương", "56 Đại lộ Bình Dương, Thủ Dầu Một", "Khách Thân Thiết", "NewCustomers", 1, 5, 1_490_000L),
            new CustomerSeedInfo("cao.xuan.truong@gmail.com", "Cao Xuân Trường", "0990012319", "Bắc Ninh", "78 Trần Hưng Đạo, Tiền An", "Khách Tiềm Năng", "NewCustomers", 1, 3, 3_500_000L),

            // 5. Promising (R=3-4, F=2, M=2, Recent: 40-55 days ago, Orders: 2, Spend: 2.5-4M)
            new CustomerSeedInfo("bui.thanh.hang@gmail.com", "Bùi Thanh Hằng", "0989012309", "Vũng Tàu", "14 Hạ Long, Phường 2", "Săn Giảm Giá", "Promising", 2, 45, 3_340_000L),
            new CustomerSeedInfo("phan.quoc.huy@gmail.com", "Phan Quốc Huy", "0909123410", "Hồ Chí Minh", "300 Nguyễn Thị Minh Khai, Quận 3", "Săn Giảm Giá", "Promising", 2, 52, 2_740_000L),

            // 6. At Risk (R=2, F=3-4, M=4, Recent: 130-180 days ago, Orders: 4-5, Spend: 10-15M)
            new CustomerSeedInfo("ngo.ngoc.ha@gmail.com", "Ngô Ngọc Hà", "0918234511", "Đồng Nai", "42 Võ Thị Sáu, Biên Hòa", "Có Nguy Cơ Rời Bỏ", "AtRisk", 4, 140, 12_600_000L),
            new CustomerSeedInfo("truong.gia.bao@gmail.com", "Trương Gia Bảo", "0927345612", "Hà Nội", "210 Xã Đàn, Đống Đa", "Có Nguy Cơ Rời Bỏ", "AtRisk", 4, 160, 11_200_000L),

            // 7. Hibernating (R=2, F=1-2, M=2, Recent: 190-240 days ago, Orders: 1-2, Spend: 2-4M)
            new CustomerSeedInfo("ly.hai.yen@gmail.com", "Lý Hải Yến", "0936456713", "Khánh Hòa", "55 Trần Phú, Nha Trang", "Cần Chăm Sóc", "Hibernating", 2, 200, 3_740_000L),
            new CustomerSeedInfo("vo.van.trieu@gmail.com", "Võ Văn Triều", "0945567814", "Hồ Chí Minh", "19 Nam Kỳ Khởi Nghĩa, Quận 1", "Cần Chăm Sóc", "Hibernating", 1, 220, 2_450_000L),

            // 8. Lost (R=1, F=1, M=1, Recent: 280-340 days ago, Orders: 1, Spend: < 1M)
            new CustomerSeedInfo("dinh.tien.dung@gmail.com", "Đinh Tiến Dũng", "0954678915", "Lâm Đồng", "18 Phan Chu Trinh, Đà Lạt", "Có Nguy Cơ Rời Bỏ", "Lost", 1, 290, 850_000L),
            new CustomerSeedInfo("chu.thanh.tam@gmail.com", "Chu Thanh Tâm", "0963789016", "Hà Nội", "90 Cầu Giấy, Quan Hoa", "Có Nguy Cơ Rời Bỏ", "Lost", 1, 320, 650_000L)
        };

        private static async Task<Dictionary<string, (IdentityUser User, CustomerSeedInfo Info)>> SeedCustomersAsync(
            StorefrontDbContext db,
            UserManager<IdentityUser> userMgr,
            Dictionary<string, CustomerTag> tags)
        {
            var result = new Dictionary<string, (IdentityUser User, CustomerSeedInfo Info)>();

            foreach (var info in CustomersList)
            {
                var user = await userMgr.FindByEmailAsync(info.Email);
                if (user is null)
                {
                    user = new IdentityUser
                    {
                        UserName = info.Email,
                        Email = info.Email,
                        EmailConfirmed = true,
                        PhoneNumber = info.Phone,
                        PhoneNumberConfirmed = true
                    };
                    var createRes = await userMgr.CreateAsync(user, "Customer@12345");
                    if (createRes.Succeeded)
                    {
                        await userMgr.AddToRoleAsync(user, "Customer");
                    }
                }

                // Profile
                var profile = await db.UserProfiles.FirstOrDefaultAsync(p => p.UserId == user.Id);
                if (profile is null)
                {
                    profile = new UserProfile
                    {
                        UserId = user.Id,
                        FullName = info.FullName,
                        Phone = info.Phone,
                        DateOfBirth = new DateOnly(1992, 6, 15),
                        CreatedAt = DateTime.UtcNow.AddDays(-365),
                        RowVersion = Array.Empty<byte>()
                    };
                    db.UserProfiles.Add(profile);
                }

                // Address
                var address = await db.UserAddresses.FirstOrDefaultAsync(a => a.UserId == user.Id && a.IsDefault);
                if (address is null)
                {
                    address = new UserAddress
                    {
                        UserId = user.Id,
                        RecipientName = info.FullName,
                        Phone = info.Phone,
                        City = info.City,
                        Line1 = info.AddressLine,
                        Country = "Vietnam",
                        IsDefault = true,
                        CreatedAt = DateTime.UtcNow.AddDays(-360),
                        RowVersion = Array.Empty<byte>()
                    };
                    db.UserAddresses.Add(address);
                }

                // Tag
                if (tags.TryGetValue(info.PrimaryTag, out var tag))
                {
                    var hasTag = await db.UserCustomerTags.AnyAsync(ut => ut.UserId == user.Id && ut.TagId == tag.Id);
                    if (!hasTag)
                    {
                        db.UserCustomerTags.Add(new UserCustomerTag
                        {
                            UserId = user.Id,
                            TagId = tag.Id,
                            AssignedAt = DateTime.UtcNow.AddDays(-info.RecentDaysOffset)
                        });
                    }
                }

                result[info.Email] = (user, info);
            }

            await db.SaveChangesAsync();
            return result;
        }

        private static async Task SeedOrdersAndLoyaltyAsync(
            StorefrontDbContext db,
            Dictionary<string, (IdentityUser User, CustomerSeedInfo Info)> customers,
            List<ProductSku> skus)
        {
            if (skus.Count == 0) return;

            var orderIndex = 100;
            var random = new Random(42);

            foreach (var kvp in customers)
            {
                var user = kvp.Value.User;
                var info = kvp.Value.Info;

                // Check if user already has orders
                var existingOrderCount = await db.Orders.CountAsync(o => o.UserId == user.Id);
                if (existingOrderCount >= info.OrdersCount) continue;

                var address = await db.UserAddresses.FirstOrDefaultAsync(a => a.UserId == user.Id);

                // Create orders distributed in time up to RecentDaysOffset
                for (int i = 0; i < info.OrdersCount; i++)
                {
                    orderIndex++;
                    var daysAgo = info.RecentDaysOffset + (info.OrdersCount - 1 - i) * 25;
                    var orderDate = DateTime.UtcNow.AddDays(-daysAgo).AddHours(random.Next(8, 20));

                    var orderNumber = $"ORD-CRM-{orderIndex:D5}";

                    // Pick 1-2 random SKUs
                    var sku1 = skus[random.Next(skus.Count)];
                    var sku2 = random.Next(2) == 0 ? skus[random.Next(skus.Count)] : null;

                    var qty1 = random.Next(1, 3);
                    var subtotal = sku1.PriceMinor * qty1;

                    var order = new Order
                    {
                        OrderNumber = orderNumber,
                        UserId = user.Id,
                        Email = user.Email,
                        Currency = "VND",
                        Status = (byte)OrderStatus.Completed,
                        SubtotalMinor = subtotal,
                        DiscountMinor = 0,
                        TaxMinor = 0,
                        ShippingMinor = 30_000L,
                        TotalMinor = subtotal + 30_000L,
                        CreatedAt = orderDate,
                        PaidAt = orderDate.AddMinutes(15),
                        CompletedAt = orderDate.AddDays(2),
                        ShipToAddressId = address?.AddressId,
                        BillToAddressId = address?.AddressId,
                        Notes = "Đơn hàng CRM được đồng bộ tự động."
                    };

                    order.OrderItems.Add(new OrderItem
                    {
                        SkuId = sku1.Id,
                        ProductName = sku1.Product?.Name ?? "Sản phẩm",
                        SkuName = sku1.SkuCode,
                        Qty = qty1,
                        UnitPriceMinor = sku1.PriceMinor,
                        DiscountMinor = 0,
                        TaxMinor = 0,
                        LineTotalMinor = sku1.PriceMinor * qty1
                    });

                    if (sku2 != null && sku2.Id != sku1.Id)
                    {
                        var qty2 = 1;
                        var item2Total = sku2.PriceMinor * qty2;
                        order.SubtotalMinor += item2Total;
                        order.TotalMinor += item2Total;

                        order.OrderItems.Add(new OrderItem
                        {
                            SkuId = sku2.Id,
                            ProductName = sku2.Product?.Name ?? "Sản phẩm",
                            SkuName = sku2.SkuCode,
                            Qty = qty2,
                            UnitPriceMinor = sku2.PriceMinor,
                            DiscountMinor = 0,
                            TaxMinor = 0,
                            LineTotalMinor = item2Total
                        });
                    }

                    // Payment
                    order.Payments.Add(new Payment
                    {
                        Provider = random.Next(2) == 0 ? "SePay" : "VNPay",
                        AmountMinor = order.TotalMinor ?? 0,
                        Status = 2, // Paid
                        PaidAt = order.PaidAt,
                        CreatedAt = orderDate
                    });

                    // Shipment
                    order.Shipments.Add(new Shipment
                    {
                        Carrier = random.Next(2) == 0 ? "GHTK" : "GHN",
                        TrackingNumber = $"VN{random.Next(10000000, 99999999)}",
                        Status = 2, // Delivered
                        ShippedAt = orderDate.AddHours(4),
                        DeliveredAt = orderDate.AddDays(2),
                        CreatedAt = orderDate
                    });

                    db.Orders.Add(order);
                    await db.SaveChangesAsync();

                    // Award loyalty points
                    await LoyaltyEngine.AddPointsForCompletedOrderAsync(db, order);
                }
            }
        }

        private static async Task SeedCustomerNotesAsync(
            StorefrontDbContext db,
            Dictionary<string, (IdentityUser User, CustomerSeedInfo Info)> customers)
        {
            if (await db.CustomerNotes.AnyAsync()) return;

            var admin = await db.Users.FirstOrDefaultAsync(u => u.Email == "admin@shop.local");
            var adminId = admin?.Id ?? "admin-system";
            var adminName = "Ban Quản Trị";

            var notesData = new[]
            {
                new { Email = "nguyen.van.an@gmail.com", Content = "Khách hàng VIP Kim Cương thân thiết lâu năm, thường mua sắm làm quà tặng công ty. Ưu tiên miễn phí ship và tặng quà lưu niệm dịp Tết.", Category = "VIPNote", Pinned = true },
                new { Email = "tran.thi.bich@gmail.com", Content = "Khách chuộng các mẫu giày tone trắng size 38-39. Khi có bộ sưu tập mới nên gọi điện tư vấn sớm.", Category = "Preference", Pinned = true },
                new { Email = "hoang.thao.my@gmail.com", Content = "Khách phản hồi dịch vụ đóng gói hàng rất kỹ và đẹp mắt. Sẵn sàng đánh giá 5 sao.", Category = "General", Pinned = false },
                new { Email = "ngo.ngoc.ha@gmail.com", Content = "Đã gọi điện hỏi thăm sau 4 tháng khách không phát sinh đơn. Khách báo vừa đi công tác về, sẽ mua sắm lại vào tuần tới.", Category = "Complaint", Pinned = true },
                new { Email = "bui.thanh.hang@gmail.com", Content = "Khách hàng rất nhạy cảm với khuyến mãi, chỉ mua khi có voucher từ 50k trở lên. Nên add vào nhóm chiến dịch Flash Sale.", Category = "Preference", Pinned = false },
            };

            foreach (var n in notesData)
            {
                if (customers.TryGetValue(n.Email, out var entry))
                {
                    db.CustomerNotes.Add(new CustomerNote
                    {
                        UserId = entry.User.Id,
                        AuthorAdminId = adminId,
                        AuthorName = adminName,
                        Content = n.Content,
                        Category = n.Category,
                        IsPinned = n.Pinned,
                        CreatedAt = DateTime.UtcNow.AddDays(-10)
                    });
                }
            }

            await db.SaveChangesAsync();
        }

        private static async Task SeedSupportTicketsAsync(
            StorefrontDbContext db,
            Dictionary<string, (IdentityUser User, CustomerSeedInfo Info)> customers)
        {
            if (await db.SupportTickets.AnyAsync()) return;

            var ticketsData = new[]
            {
                new
                {
                    Code = "TK-202611-0001",
                    Email = "nguyen.mai.anh@gmail.com",
                    Subject = "Tư vấn chọn size giày Air Force 1 cho người có bàn chân bè",
                    Category = "GeneralInquiry",
                    Priority = "Normal",
                    Status = "Open",
                    Messages = new[]
                    {
                        new { Type = "Customer", Msg = "Chào shop, chân mình dài 25.5cm nhưng bề ngang hơi bè thì nên lấy size 40 hay 41 để không bị kích mũi vậy ạ?" },
                        new { Type = "Agent", Msg = "Dạ chào bạn Mai Anh! Form Air Force 1 chuẩn unisex tương đối thoải mái, tuy nhiên nếu chân bè ngang shop khuyên bạn nên tăng nửa size hoặc chọn size 41 mang tất dày sẽ rất êm chân nhé ạ." }
                    }
                },
                new
                {
                    Code = "TK-202611-0002",
                    Email = "doan.minh.tri@gmail.com",
                    Subject = "Hỏi lịch giao hàng dự kiến tại thành phố Huế",
                    Category = "OrderIssue",
                    Priority = "High",
                    Status = "InProgress",
                    Messages = new[]
                    {
                        new { Type = "Customer", Msg = "Đơn hàng của mình báo đã xuất kho từ hôm qua, không biết khi nào bưu tá phát tại TP Huế vậy shop?" },
                        new { Type = "Agent", Msg = "Dạ chào anh Trí, đơn hàng của anh đang trên chuyến xe trung chuyển Đà Nẵng - Huế, dự kiến chiều nay hoặc sáng mai bưu tá sẽ liên hệ giao hàng tận nơi cho anh ạ!" }
                    }
                },
                new
                {
                    Code = "TK-202611-0003",
                    Email = "le.hoang.nam@gmail.com",
                    Subject = "Hỗ trợ đổi màu áo sơ mi Oxford từ Xanh sang Trắng",
                    Category = "ReturnRefund",
                    Priority = "Normal",
                    Status = "Resolved",
                    Messages = new[]
                    {
                        new { Type = "Customer", Msg = "Mình vừa nhận áo hôm qua nhưng thấy màu xanh hơi tối, mình có thể đổi sang màu Trắng size M được không?" },
                        new { Type = "Agent", Msg = "Dạ hoàn toàn được anh Nam nhé! Cửa hàng đã tạo mã đổi hàng miễn phí 1 chiều cho anh, anh chỉ cần giữ nguyên tem mác áo là được ạ." },
                        new { Type = "Customer", Msg = "Cảm ơn shop nhiều, dịch vụ CSKH rất chu đáo!" }
                    }
                },
                new
                {
                    Code = "TK-202611-0004",
                    Email = "hoang.thao.my@gmail.com",
                    Subject = "Yêu cầu xuất hóa đơn điện tử VAT công ty",
                    Category = "GeneralInquiry",
                    Priority = "Normal",
                    Status = "Closed",
                    Messages = new[]
                    {
                        new { Type = "Customer", Msg = "Shop gửi giúp mình hóa đơn VAT điện tử về email cty@gmail.com với nhé." },
                        new { Type = "Agent", Msg = "Dạ kế toán bên em đã phát hành hóa đơn điện tử và gửi vào hòm thư công ty của chị rồi ạ. Cảm ơn chị Thảo My!" }
                    }
                }
            };

            foreach (var t in ticketsData)
            {
                if (customers.TryGetValue(t.Email, out var entry))
                {
                    var ticket = new SupportTicket
                    {
                        TicketCode = t.Code,
                        UserId = entry.User.Id,
                        Subject = t.Subject,
                        Category = t.Category,
                        Priority = t.Priority,
                        Status = t.Status,
                        CreatedAt = DateTime.UtcNow.AddDays(-5),
                        ResolvedAt = t.Status == "Resolved" || t.Status == "Closed" ? DateTime.UtcNow.AddDays(-1) : null,
                        ClosedAt = t.Status == "Closed" ? DateTime.UtcNow.AddHours(-12) : null
                    };

                    foreach (var m in t.Messages)
                    {
                        ticket.Messages.Add(new TicketMessage
                        {
                            SenderType = m.Type,
                            SenderId = m.Type == "Customer" ? entry.User.Id : "agent-staff",
                            SenderName = m.Type == "Customer" ? entry.Info.FullName : "CSKH Cửa Hàng",
                            Message = m.Msg,
                            CreatedAt = DateTime.UtcNow.AddDays(-4)
                        });
                    }

                    db.SupportTickets.Add(ticket);
                }
            }

            await db.SaveChangesAsync();
        }

        private static async Task SeedAbandonedCartsAsync(
            StorefrontDbContext db,
            Dictionary<string, (IdentityUser User, CustomerSeedInfo Info)> customers,
            List<ProductSku> skus)
        {
            if (await db.Carts.AnyAsync(c => c.CartItems.Any())) return;

            var targetEmails = new[]
            {
                "dang.tuan.kiet@gmail.com",
                "bui.thanh.hang@gmail.com",
                "vu.dinh.khoi@gmail.com",
                "phan.quoc.huy@gmail.com"
            };

            var random = new Random(101);

            foreach (var email in targetEmails)
            {
                if (customers.TryGetValue(email, out var entry))
                {
                    var cart = new Cart
                    {
                        UserId = entry.User.Id,
                        Status = (byte)CartStatus.Active,
                        CreatedAt = DateTime.UtcNow.AddDays(-random.Next(2, 5)),
                        UpdatedAt = DateTime.UtcNow.AddHours(-random.Next(10, 40))
                    };

                    var sku = skus[random.Next(skus.Count)];
                    cart.CartItems.Add(new CartItem
                    {
                        SkuId = sku.Id,
                        Quantity = random.Next(1, 3),
                        PriceMinorSnapshot = sku.PriceMinor,
                        AddedAt = cart.CreatedAt,
                        IsSelected = true
                    });

                    db.Carts.Add(cart);
                }
            }

            await db.SaveChangesAsync();
        }

        private static async Task SyncEnterpriseCustomersAsync(StorefrontDbContext db)
        {
            Console.WriteLine(">> [CRM Seeder] Synchronizing Enterprise Customers...");

            var nonAdminUsers = await db.Users
                .Where(u => u.Email != "admin@shop.local" && u.Email != "staff@shop.local")
                .ToListAsync();

            var profiles = await db.UserProfiles.ToDictionaryAsync(p => p.UserId, p => p);
            var existingCustomers = await db.Customers.ToDictionaryAsync(c => c.UserId ?? "", c => c);

            foreach (var user in nonAdminUsers)
            {
                profiles.TryGetValue(user.Id, out var profile);

                // Get customer's orders
                var userOrders = await db.Orders.Where(o => o.UserId == user.Id).ToListAsync();
                var completedOrders = userOrders.Where(o => o.Status == (byte)OrderStatus.Completed || o.Status == (byte)OrderStatus.Delivered).ToList();
                var totalSpend = completedOrders.Sum(o => o.TotalMinor ?? 0);
                var totalOrders = completedOrders.Count;
                var firstSeen = userOrders.Any() ? userOrders.Min(o => o.CreatedAt) : profile?.CreatedAt ?? DateTime.UtcNow;
                var lastSeen = userOrders.Any() ? userOrders.Max(o => o.CreatedAt) : DateTime.UtcNow;

                if (!existingCustomers.TryGetValue(user.Id, out var customer))
                {
                    customer = new Customer
                    {
                        UserId = user.Id,
                        FullName = profile?.FullName ?? user.UserName ?? "Khách hàng",
                        Phone = user.PhoneNumber ?? profile?.Phone,
                        Email = user.Email,
                        CustomerType = "Individual",
                        Source = "Web",
                        DateOfBirth = profile?.DateOfBirth,
                        TotalSpendMinor = totalSpend,
                        TotalOrdersCount = totalOrders,
                        FirstSeenAt = firstSeen,
                        LastSeenAt = lastSeen,
                        CreatedAt = profile?.CreatedAt ?? DateTime.UtcNow
                    };
                    db.Customers.Add(customer);
                    await db.SaveChangesAsync();
                    existingCustomers[user.Id] = customer;
                }
                else
                {
                    customer.TotalSpendMinor = totalSpend;
                    customer.TotalOrdersCount = totalOrders;
                    customer.LastSeenAt = lastSeen;
                }

                // Link CustomerId to user's orders
                foreach (var o in userOrders.Where(o => o.CustomerId == null))
                {
                    o.CustomerId = customer.CustomerId;
                }

                // Link CustomerId to user's notes
                var notes = await db.CustomerNotes.Where(n => n.UserId == user.Id && n.CustomerId == null).ToListAsync();
                foreach (var n in notes) n.CustomerId = customer.CustomerId;

                // Link CustomerId to user's tickets
                var tickets = await db.SupportTickets.Where(t => t.UserId == user.Id && t.CustomerId == null).ToListAsync();
                foreach (var t in tickets) t.CustomerId = customer.CustomerId;

                // Link CustomerId to loyalty profile
                var loyalty = await db.UserLoyaltyProfiles.FirstOrDefaultAsync(l => l.UserId == user.Id && l.CustomerId == null);
                if (loyalty != null) loyalty.CustomerId = customer.CustomerId;

                // Link CustomerId to RFM
                var rfm = await db.CustomerRfmScores.FirstOrDefaultAsync(r => r.UserId == user.Id && r.CustomerId == null);
                if (rfm != null) rfm.CustomerId = customer.CustomerId;
            }

            await db.SaveChangesAsync();
            Console.WriteLine($">> [CRM Seeder] Synchronized {existingCustomers.Count} Enterprise Customers!");
        }

        private static async Task SeedCustomerActivitiesAsync(StorefrontDbContext db)
        {
            if (await db.CustomerActivities.AnyAsync()) return;

            Console.WriteLine(">> [CRM Seeder] Generating Customer Activity Stream (Timeline)...");

            var orders = await db.Orders.Include(o => o.Payments).Where(o => o.CustomerId != null).ToListAsync();
            var tickets = await db.SupportTickets.Where(t => t.CustomerId != null).ToListAsync();
            var notes = await db.CustomerNotes.Where(n => n.CustomerId != null).ToListAsync();

            var activities = new List<CustomerActivity>();

            foreach (var order in orders)
            {
                activities.Add(new CustomerActivity
                {
                    CustomerId = order.CustomerId!.Value,
                    UserId = order.UserId,
                    EventType = "OrderPlaced",
                    Title = $"Đặt đơn hàng #{order.OrderNumber}",
                    Description = $"Đơn hàng hoàn tất trị giá {(order.TotalMinor ?? 0):N0} đ qua cổng {order.Payments.FirstOrDefault()?.Provider ?? "COD"}.",
                    MetadataJson = $"{{\"orderId\": {order.OrderId}, \"orderNumber\": \"{order.OrderNumber}\", \"totalMinor\": {order.TotalMinor ?? 0}, \"status\": {order.Status}}}",
                    PerformedBy = "Customer",
                    CreatedAt = order.CreatedAt
                });

                if (order.Status == (byte)OrderStatus.Completed || order.Status == (byte)OrderStatus.Delivered)
                {
                    activities.Add(new CustomerActivity
                    {
                        CustomerId = order.CustomerId!.Value,
                        UserId = order.UserId,
                        EventType = "OrderStatusChanged",
                        Title = $"Đơn hàng #{order.OrderNumber} đã giao thành công",
                        Description = "Bưu tá đã phát thành công đến tay khách hàng.",
                        MetadataJson = $"{{\"orderId\": {order.OrderId}, \"status\": \"Delivered\"}}",
                        PerformedBy = "System: GHN / GHTK",
                        CreatedAt = order.CompletedAt ?? order.CreatedAt.AddDays(2)
                    });
                }
            }

            foreach (var ticket in tickets)
            {
                activities.Add(new CustomerActivity
                {
                    CustomerId = ticket.CustomerId!.Value,
                    UserId = ticket.UserId,
                    EventType = "TicketCreated",
                    Title = $"Gửi yêu cầu hỗ trợ #{ticket.TicketCode}",
                    Description = $"{ticket.Subject} ({ticket.Category})",
                    MetadataJson = $"{{\"ticketId\": {ticket.Id}, \"ticketCode\": \"{ticket.TicketCode}\", \"priority\": \"{ticket.Priority}\"}}",
                    PerformedBy = "Customer",
                    CreatedAt = ticket.CreatedAt
                });
            }

            foreach (var note in notes)
            {
                activities.Add(new CustomerActivity
                {
                    CustomerId = note.CustomerId!.Value,
                    UserId = note.UserId,
                    EventType = "NoteAdded",
                    Title = $"Ghi chú nội bộ CSKH ({note.Category})",
                    Description = note.Content,
                    MetadataJson = $"{{\"noteId\": {note.Id}, \"isPinned\": {note.IsPinned.ToString().ToLower()}}}",
                    PerformedBy = note.AuthorName,
                    CreatedAt = note.CreatedAt
                });
            }

            db.CustomerActivities.AddRange(activities);
            await db.SaveChangesAsync();
            Console.WriteLine($">> [CRM Seeder] Generated {activities.Count} Customer Activity Stream events!");
        }
    }
}
