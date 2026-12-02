using ECommerce_API.Common.Models;
using ECommerce_Application.Common.Interfaces;
using ECommerce_Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;

namespace ECommerce_API.Modules.Marketing.Features.Coupons
{
    public static class GenerateCoupons
    {
        public sealed record Command(int PromotionId, int Count) : IRequest<List<string>>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command, List<string>>
        {
            public async Task<List<string>> Handle(Command c, CancellationToken ct)
            {
                var promotion = await db.Promotions.FindAsync([c.PromotionId], ct);
                if (promotion == null) throw new InvalidOperationException("Promotion not found.");

                var generatedCodes = new List<string>();
                var couponsToInsert = new List<Coupon>();

                // Simple random code generator
                var random = new Random();
                const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

                for (int i = 0; i < c.Count; i++)
                {
                    var code = new string(Enumerable.Repeat(chars, 8).Select(s => s[random.Next(s.Length)]).ToArray());
                    // In a real system, we'd ensure uniqueness of the code. 
                    // To be safe, we prefix it with promotion ID or a specific prefix to avoid global collisions.
                    code = $"P{promotion.PromotionId}-{code}";
                    
                    generatedCodes.Add(code);
                    couponsToInsert.Add(new Coupon
                    {
                        PromotionId = promotion.PromotionId,
                        Code = code,
                        IsRedeemed = false,
                        OwnerId = null
                    });
                }

                db.Coupons.AddRange(couponsToInsert);
                await db.SaveChangesAsync(ct);

                return generatedCodes;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/promotions/{promotionId}/coupons/generate", async (int promotionId, int count, ISender mediator, CancellationToken ct) =>
                {
                    if (count <= 0 || count > 1000) return Results.BadRequest(ApiResponse.Fail("Lỗi dữ liệu", "Count must be between 1 and 1000."));
                    
                    var codes = await mediator.Send(new Command(promotionId, count), ct);
                    return Results.Ok(ApiResponse.Success(codes));
                })
                .WithName("GenerateCoupons")
                .WithTags("Coupons")
                .RequireAuthorization(Permissions.Promotions.Create); // Temporary
            }
        }
    }
}
