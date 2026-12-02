using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ECommerce_API.Modules.Storefront.Persistence;

namespace ECommerce_Infrastructure.Identity
{
    public static class Seeding
    {
        public static async Task SeedAsync(
            IServiceProvider sp,
            IHostEnvironment environment,
            IConfiguration configuration)
        {
            using var scope = sp.CreateScope();
            var services = scope.ServiceProvider;

            var db = services.GetRequiredService<StorefrontDbContext>();
            await db.Database.MigrateAsync();

            var roleMgr = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userMgr = services.GetRequiredService<UserManager<IdentityUser>>();

            // 1. Seed base roles in all environments
            string[] roles = ["Admin", "Staff", "Customer"];
            foreach (var r in roles)
            {
                if (!await roleMgr.RoleExistsAsync(r))
                {
                    await roleMgr.CreateAsync(new IdentityRole(r));
                    Console.WriteLine($"[Seeding] Created role: {r}");
                }
            }

            // 2. Seed initial Admin account
            // Development: default local dev credentials; Production/Staging: only if Seed:AdminEmail & Seed:AdminPassword are provided via env vars.
            var adminEmail = environment.IsDevelopment()
                ? (configuration["Seed:AdminEmail"] ?? "admin@shop.local")
                : configuration["Seed:AdminEmail"];
            var adminPassword = environment.IsDevelopment()
                ? (configuration["Seed:AdminPassword"] ?? "Admin@12345")
                : configuration["Seed:AdminPassword"];

            if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
            {
                var admin = await userMgr.FindByEmailAsync(adminEmail);
                if (admin is null)
                {
                    admin = new IdentityUser
                    {
                        UserName = adminEmail,
                        Email = adminEmail,
                        EmailConfirmed = true
                    };
                    var result = await userMgr.CreateAsync(admin, adminPassword);
                    if (result.Succeeded)
                        Console.WriteLine($"[Seeding] Created admin: {adminEmail}");
                    else
                        Console.WriteLine($"[Seeding] Failed to create admin: {string.Join(", ", result.Errors.Select(e => e.Description))}");
                }
                if (admin is not null && !await userMgr.IsInRoleAsync(admin, "Admin"))
                    await userMgr.AddToRoleAsync(admin, "Admin");
            }
            else if (!environment.IsDevelopment())
            {
                Console.WriteLine("[Seeding] Skipping initial admin creation (Seed:AdminEmail / Seed:AdminPassword not set).");
            }

            // 3. Development-only Staff account & rich CRM demo data
            if (environment.IsDevelopment())
            {
                var staffEmail = "staff@shop.local";
                var staff = await userMgr.FindByEmailAsync(staffEmail);
                if (staff is null)
                {
                    staff = new IdentityUser
                    {
                        UserName = staffEmail,
                        Email = staffEmail,
                        EmailConfirmed = true
                    };
                    var result = await userMgr.CreateAsync(staff, "Staff@12345");
                    if (result.Succeeded)
                        Console.WriteLine($"[Seeding] Created staff: {staffEmail}");
                    else
                        Console.WriteLine($"[Seeding] Failed to create staff: {string.Join(", ", result.Errors.Select(e => e.Description))}");
                }
                if (staff is not null && !await userMgr.IsInRoleAsync(staff, "Staff"))
                    await userMgr.AddToRoleAsync(staff, "Staff");

                await CrmSeeder.SeedCrmDataAsync(db, userMgr, roleMgr);
            }

            Console.WriteLine($"[Seeding] Completed for environment: {environment.EnvironmentName}");
        }
    }
}
