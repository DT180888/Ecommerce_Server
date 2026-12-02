using ECommerce_API.Infrastructure.Auth;
using ECommerce_API.Infrastructure.Services.ImageStorage;
using ECommerce_API.Common.Security;
using ECommerce_API.Modules.CRM.Contracts;
using ECommerce_API.Modules.CRM.Persistence;
using ECommerce_API.Modules.Storefront.Contracts;
using ECommerce_API.Modules.Storefront.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Text;
using System.Threading.Tasks;

namespace ECommerce_API.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration cfg)
        {
            var cs = cfg.GetConnectionString("SqlServer") ?? throw new InvalidOperationException("Missing ConnectionStrings:SqlServer");
            
            // Storefront & Core Identity Context (Schema 'ecom') - Isolated Migration History Table
            services.AddDbContext<StorefrontDbContext>(o => o.UseSqlServer(cs, sql =>
                sql.MigrationsHistoryTable("__EFMigrationsHistory_Storefront", "ecom")));
            services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<StorefrontDbContext>());
            services.AddScoped<IStorefrontDbContext>(sp => sp.GetRequiredService<StorefrontDbContext>());

            // Standalone CRM Context (Schema 'crm') - Ready for Microservice Extraction
            services.AddDbContext<CrmDbContext>(o => o.UseSqlServer(cs, sql =>
                sql.MigrationsHistoryTable("__EFMigrationsHistory_Crm", "crm")));
            services.AddScoped<ICrmDbContext>(sp => sp.GetRequiredService<CrmDbContext>());

            // Identity
            services.AddIdentityCore<IdentityUser>(o =>
            {
                o.Password.RequireNonAlphanumeric = false;
                o.Password.RequireUppercase = false;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<StorefrontDbContext>()
            .AddDefaultTokenProviders();

            // JWT
            services.Configure<JwtOptions>(cfg.GetSection("Jwt"));
            var jwt = cfg.GetSection("Jwt").Get<JwtOptions>()!;

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(o =>
                {
                    o.TokenValidationParameters = new()
                    {
                        ValidateIssuer = true,
                        ValidIssuer = jwt.Issuer,
                        ValidateAudience = true,
                        ValidAudience = jwt.Audience,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey =
                            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.FromMinutes(1)
                    };

                    o.Events = new()
                    {
                        OnAuthenticationFailed = ctx =>
                        {
                            Console.WriteLine("JWT fail: " + ctx.Exception.Message);
                            return Task.CompletedTask;
                        }
                    };
                });

            services.Configure<ImageStorageOptions>(cfg.GetSection("ImageStorage"));
            
            // Phân quyền nâng cao
            services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
            services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
            
            services.AddAuthorization();

            return services;
        }
    }
}
