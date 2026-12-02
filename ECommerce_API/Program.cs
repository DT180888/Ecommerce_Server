using ECommerce_API.Infrastructure.Services.ImageStorage;
using ECommerce_API.Middleware;
using ECommerce_API.Infrastructure.Services.Auth;
using ECommerce_API.Common.Extensions;
using ECommerce_API.Infrastructure;
using ECommerce_API.Infrastructure.Auth;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

using ECommerce_API.Modules;

var builder = WebApplication.CreateBuilder(args);

// Register Infrastructure (DbContext, Identity, Auth config)
builder.Services.AddInfrastructure(builder.Configuration);

// Register Macro-Modules (Cách 2: Headless CRM & Storefront Architecture)
builder.Services.AddCrmMacroModule(builder.Configuration);
builder.Services.AddStorefrontMacroModule(builder.Configuration);

// Assembly Scanning for DI Services, MediatR, and FluentValidation
builder.Services.AddAssemblyScannedServices();

// Assembly Scanning for Minimal API Endpoints
builder.Services.AddEndpoints();


// Register Background Services

builder.Services.AddHostedService<TempImageCleanupService>();



builder.Services.AddHttpContextAccessor();

// Global Exception Handler registration
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "ECommerce_API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new()
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Nhập: Bearer {token}"
    });
    c.AddSecurityRequirement(new()
    {
        {
            new() { Reference = new() { Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
    c.CustomSchemaIds(t => t.FullName!.Replace("+", "."));
    c.SupportNonNullableReferenceTypes();

    c.MapType<IFormFile>(() => new OpenApiSchema
    {
        Type = "string",
        Format = "binary"
    });
});

var configuredOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
var allowedOrigins = configuredOrigins.Length > 0
    ? configuredOrigins
    : builder.Environment.IsDevelopment()
        ? new[]
        {
            "http://localhost:5174",
            "https://localhost:5174",
            "http://localhost:5173",
            "https://localhost:5173"
        }
        : Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials();
        }
    });
});

var app = builder.Build();

// 1. Global Exception Handler must be the first middleware to catch all unhandled exceptions
app.UseExceptionHandler();

// 2. Swagger in Development
if (app.Environment.IsDevelopment()) 
{ 
    app.UseSwagger(); 
    app.UseSwaggerUI(); 
}

// 3. Redirection & Static Files & CORS
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseCors("FrontendPolicy");

// 4. Authentication & Authorization
app.UseAuthentication();
app.UseAuthorization();

// 5. Map Minimal API Endpoints
app.MapEndpoints();

await Seeding.SeedAsync(app.Services, app.Environment, app.Configuration);

app.Run();
