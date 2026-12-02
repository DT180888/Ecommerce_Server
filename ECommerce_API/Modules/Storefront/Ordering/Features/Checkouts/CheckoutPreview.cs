using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Modules.Ordering.Contracts;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Ordering.Features.Checkouts
{
    public static class CheckoutPreview
    {
        public sealed record Query(
            string UserId,
            long ShipToAddressId,
            long? BillToAddressId,
            string? CouponCode = null
        ) : IRequest<Response>;

        public sealed record Response(
            List<ItemResponse> Items,
            long SubtotalMinor,
            long DiscountMinor,
            long ShippingMinor,
            long TaxMinor,
            long TotalMinor,
            long ShipToAddressId,
            long BillToAddressId,
            string? AppliedCoupon,
            string? ShippingTier = null,
            string? EstimatedDelivery = null
        );

        public sealed record ItemResponse(
            long SkuId,
            string ProductName,
            string SkuCode,
            int Quantity,
            long UnitPriceMinor,
            long LineTotalMinor
        );

        public sealed class Validator : AbstractValidator<Query>
        {
            public Validator()
            {
                RuleFor(x => x.UserId).NotEmpty();
                RuleFor(x => x.ShipToAddressId).GreaterThan(0);
            }
        }

        internal sealed class Handler(
            IApplicationDbContext db,
            IShippingFeeCalculator shippingFeeCalculator
        ) : IRequestHandler<Query, Response>
        {
            public async Task<Response> Handle(Query q, CancellationToken ct)
            {
                var cart = await db.Carts
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.UserId == q.UserId, ct);

                if (cart is null)
                {
                    return new Response(
                        new List<ItemResponse>(),
                        0, 0, 0, 0, 0,
                        q.ShipToAddressId,
                        q.BillToAddressId ?? q.ShipToAddressId,
                        null,
                        null,
                        null
                    );
                }

                var items = await db.CartItems
                    .AsNoTracking()
                    .Where(x => x.CartId == cart.CartId && x.IsSelected)
                    .Join(db.ProductSkus.Include(s => s.Product).ThenInclude(p => p.ProductCategories),
                          ci => ci.SkuId,
                          sku => sku.Id,
                          (ci, sku) => new
                          {
                              SkuId = sku.Id,
                              ProductName = sku.Product.Name,
                              SkuCode = sku.SkuCode,
                              Quantity = ci.Quantity,
                              UnitPriceMinor = sku.PriceMinor,
                              LineTotalMinor = sku.PriceMinor * ci.Quantity,
                              ProductId = sku.Product.ProductID,
                              CategoryIds = sku.Product.ProductCategories.Select(pc => pc.CategoryId).ToList()
                          })
                    .ToListAsync(ct);

                var itemResponses = items.Select(x => new ItemResponse(
                    x.SkuId, x.ProductName, x.SkuCode, x.Quantity, x.UnitPriceMinor, x.LineTotalMinor
                )).ToList();

                var subtotal = items.Sum(x => x.LineTotalMinor);
                var totalQuantity = items.Sum(x => x.Quantity);

                // Fetch shipping address for dynamic fee calculation
                var address = await db.UserAddresses
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.AddressId == q.ShipToAddressId && a.UserId == q.UserId && !a.IsDeleted, ct);

                var shippingResult = shippingFeeCalculator.CalculateShippingFee(
                    address?.City,
                    address?.State,
                    subtotal,
                    totalQuantity
                );
                var shipping = shippingResult.FeeMinor;
                long discount = 0; 
                string? appliedCoupon = null;

                if (!string.IsNullOrEmpty(q.CouponCode))
                {
                    var coupon = await db.Coupons
                        .Include(x => x.Promotion)
                            .ThenInclude(p => p.PromotionCategories)
                        .Include(x => x.Promotion)
                            .ThenInclude(p => p.PromotionProducts)
                        .FirstOrDefaultAsync(x => x.Code == q.CouponCode && !x.IsRedeemed, ct);

                    if (coupon != null && coupon.Promotion.IsActive)
                    {
                        var p = coupon.Promotion;
                        var now = DateTime.UtcNow;
                        if ((!p.StartsAt.HasValue || p.StartsAt <= now) && (!p.EndsAt.HasValue || p.EndsAt >= now))
                        {
                            // Calculate eligible subtotal based on scope
                            long eligibleSubtotal = 0;
                            var promoCatIds = p.PromotionCategories.Select(x => x.CategoryId).ToList();
                            var promoProdIds = p.PromotionProducts.Select(x => x.ProductId).ToList();

                            foreach (var item in items)
                            {
                                bool isEligible = false;
                                if (p.Scope == 0) // Entire Order
                                    isEligible = true;
                                else if (p.Scope == 1) // Specific Categories
                                    isEligible = item.CategoryIds.Any(c => promoCatIds.Contains(c));
                                else if (p.Scope == 2) // Specific Products
                                    isEligible = promoProdIds.Contains(item.ProductId);

                                if (isEligible)
                                    eligibleSubtotal += item.LineTotalMinor;
                            }

                            // Check Min Order Amount
                            if (!p.MinOrderAmount.HasValue || eligibleSubtotal >= p.MinOrderAmount.Value)
                            {
                                appliedCoupon = coupon.Code;
                                if (p.Type == 0) // Percentage
                                {
                                    discount = (long)(eligibleSubtotal * (p.Value / 100.0));
                                    if (p.MaxDiscountAmount.HasValue && discount > p.MaxDiscountAmount.Value)
                                    {
                                        discount = p.MaxDiscountAmount.Value;
                                    }
                                }
                                else // Fixed amount
                                {
                                    discount = p.Value;
                                }

                                if (discount > eligibleSubtotal) discount = eligibleSubtotal;
                            }
                        }
                    }
                }

                if (discount > subtotal) discount = subtotal;

                var tax = 0; // Tax is 0 (already included in item price)
                var total = subtotal + shipping - discount + tax;

                return new Response(
                    itemResponses,
                    subtotal,
                    discount,
                    shipping,
                    tax,
                    total,
                    q.ShipToAddressId,
                    q.BillToAddressId ?? q.ShipToAddressId,
                    appliedCoupon,
                    shippingResult.TierName,
                    shippingResult.EstimatedDelivery
                );
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/checkout/preview", async (
                    long shipToAddressId,
                    long? billToAddressId,
                    string? couponCode,
                    IUserContext userContext,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var userId = userContext.UserId;
                    if (string.IsNullOrEmpty(userId)) return Results.Unauthorized();

                    var res = await mediator.Send(new Query(userId, shipToAddressId, billToAddressId, couponCode), ct);
                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("CheckoutPreview")
                .WithTags("Checkout")
                .RequireAuthorization();
            }
        }
    }
}
