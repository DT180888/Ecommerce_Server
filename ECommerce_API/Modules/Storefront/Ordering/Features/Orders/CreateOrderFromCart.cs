using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_Domain.Entities;
using ECommerce_Domain.Enums;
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

using ECommerce_Application.Common.Interfaces;
using ECommerce_API.Modules.Ordering.Contracts;
using ECommerce_API.Common.Contracts.Events;

namespace ECommerce_API.Modules.Ordering.Features.Orders
{
    public static class CreateOrderFromCart
    {
        public sealed record Request(
            long ShipToAddressId,
            long? BillToAddressId,
            string? Notes,
            string? CouponCode = null
        );

        public sealed record Command(
            string UserId,
            string Email,
            long ShipToAddressId,
            long? BillToAddressId,
            string? Notes,
            string? CouponCode = null
        ) : IRequest<Response>;

        public sealed record Response(long OrderId, string OrderNumber);

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.UserId).NotEmpty();
                RuleFor(x => x.ShipToAddressId).GreaterThan(0);
            }
        }

        internal sealed class Handler(
            IApplicationDbContext db,
            IEmailSender emailSender,
            IEmailTemplateService emailTemplateService,
            IShippingFeeCalculator shippingFeeCalculator,
            IPublisher publisher
        ) : IRequestHandler<Command, Response>
        {
            public async Task<Response> Handle(Command c, CancellationToken ct)
            {
                // 1. Get active cart
                var cart = await db.Carts
                    .Include(x => x.CartItems)
                    .FirstOrDefaultAsync(x => x.UserId == c.UserId, ct);

                if (cart is null)
                    throw new InvalidOperationException("Cart not found.");

                var selectedItems = cart.CartItems.Where(x => x.IsSelected).ToList();
                if (!selectedItems.Any())
                    throw new InvalidOperationException("No items selected in cart.");

                // 2. Fetch SKUs and Inventories
                var skuIds = selectedItems.Select(x => x.SkuId).ToList();
                var skus = await db.ProductSkus
                    .Include(s => s.Product).ThenInclude(p => p.ProductCategories)
                    .Where(s => skuIds.Contains(s.Id) && s.IsActive)
                    .ToDictionaryAsync(s => s.Id, ct);

                var inventories = await db.Inventories
                    .Where(i => skuIds.Contains(i.SkuId))
                    .ToDictionaryAsync(i => i.SkuId, ct);

                // 3. Validate stock & prepare items
                var now = DateTime.UtcNow;
                var orderItems = new List<OrderItem>();
                long subtotal = 0;

                foreach (var item in selectedItems)
                {
                    if (!skus.TryGetValue(item.SkuId, out var sku))
                        throw new InvalidOperationException($"Product SKU with ID {item.SkuId} is not active or does not exist.");

                    if (!inventories.TryGetValue(item.SkuId, out var inventory))
                        throw new InvalidOperationException($"Inventory for SKU {sku.SkuCode} not found.");

                    // Check available stock
                    var available = inventory.QuantityOnHand - inventory.QuantityReserved;
                    if (available < item.Quantity)
                        throw new InvalidOperationException($"Insufficient stock for SKU: {sku.SkuCode}. Available: {available}, Requested: {item.Quantity}");

                    var itemTotal = sku.PriceMinor * item.Quantity;
                    subtotal += itemTotal;

                    orderItems.Add(new OrderItem
                    {
                        SkuId = sku.Id,
                        ProductName = sku.Product.Name,
                        SkuName = sku.SkuCode,
                        Qty = item.Quantity,
                        UnitPriceMinor = sku.PriceMinor,
                        DiscountMinor = 0,
                        TaxMinor = 0,
                        LineTotalMinor = itemTotal
                    });

                    // Reserve inventory
                    inventory.QuantityReserved += item.Quantity;
                    inventory.UpdatedAt = now;
                }

                // 4. Validate shipping address & calculate dynamic shipping fee
                var shipAddress = await db.UserAddresses
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.AddressId == c.ShipToAddressId && a.UserId == c.UserId && !a.IsDeleted, ct);

                if (shipAddress == null)
                    throw new InvalidOperationException("Địa chỉ giao hàng không hợp lệ hoặc không tồn tại.");

                var totalQuantity = selectedItems.Sum(x => x.Quantity);
                var shippingResult = shippingFeeCalculator.CalculateShippingFee(
                    shipAddress.City,
                    shipAddress.State,
                    subtotal,
                    totalQuantity
                );
                var shipping = shippingResult.FeeMinor;
                long discount = 0;
                Coupon? appliedCoupon = null;

                if (!string.IsNullOrEmpty(c.CouponCode))
                {
                    appliedCoupon = await db.Coupons
                        .Include(x => x.Promotion)
                            .ThenInclude(p => p.PromotionCategories)
                        .Include(x => x.Promotion)
                            .ThenInclude(p => p.PromotionProducts)
                        .FirstOrDefaultAsync(x => x.Code == c.CouponCode && !x.IsRedeemed, ct);

                    if (appliedCoupon == null) throw new InvalidOperationException("Coupon is invalid or already redeemed.");
                    if (!appliedCoupon.Promotion.IsActive) throw new InvalidOperationException("Promotion is not active.");

                    var p = appliedCoupon.Promotion;
                    if ((p.StartsAt.HasValue && p.StartsAt > now) || (p.EndsAt.HasValue && p.EndsAt < now))
                        throw new InvalidOperationException("Promotion is expired or not started.");

                    if (p.MaxRedemptions.HasValue && p.RedemptionsCount >= p.MaxRedemptions.Value)
                        throw new InvalidOperationException("Promotion has reached its redemption limit.");

                    // Calculate eligible subtotal based on scope
                    long eligibleSubtotal = 0;
                    var promoCatIds = p.PromotionCategories.Select(x => x.CategoryId).ToList();
                    var promoProdIds = p.PromotionProducts.Select(x => x.ProductId).ToList();

                    foreach (var item in orderItems)
                    {
                        var sku = skus[item.SkuId];
                        bool isEligible = false;
                        if (p.Scope == 0) // Entire Order
                            isEligible = true;
                        else if (p.Scope == 1) // Specific Categories
                            isEligible = sku.Product.ProductCategories.Any(c => promoCatIds.Contains(c.CategoryId));
                        else if (p.Scope == 2) // Specific Products
                            isEligible = promoProdIds.Contains(sku.Product.ProductID);

                        if (isEligible)
                            eligibleSubtotal += item.LineTotalMinor ?? 0;
                    }

                    if (p.MinOrderAmount.HasValue && eligibleSubtotal < p.MinOrderAmount.Value)
                        throw new InvalidOperationException("Chưa đạt giá trị đơn hàng tối thiểu để áp dụng mã này.");

                    if (p.Type == 0) // Percentage
                    {
                        discount = (long)(eligibleSubtotal * (p.Value / 100.0));
                        if (p.MaxDiscountAmount.HasValue && discount > p.MaxDiscountAmount.Value)
                        {
                            discount = p.MaxDiscountAmount.Value;
                        }
                    }
                    else
                    {
                        discount = p.Value;
                    }

                    if (discount > eligibleSubtotal) discount = eligibleSubtotal;
                }

                if (discount > subtotal) discount = subtotal;

                var tax = 0;
                var total = subtotal + shipping - discount + tax;

                var customer = await db.Customers.FirstOrDefaultAsync(cu => cu.UserId == c.UserId, ct);

                var order = new Order
                {
                    OrderNumber = $"ORD-{Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper()}",
                    UserId = c.UserId,
                    CustomerId = customer?.CustomerId,
                    Email = c.Email,
                    Status = (byte)OrderStatus.AwaitingPayment,
                    Currency = "VND",
                    SubtotalMinor = subtotal,
                    ShippingMinor = shipping,
                    DiscountMinor = discount,
                    TaxMinor = tax,
                    TotalMinor = total,
                    ShipToAddressId = c.ShipToAddressId,
                    BillToAddressId = c.BillToAddressId ?? c.ShipToAddressId,
                    Notes = c.Notes,
                    CreatedAt = now,
                    ExpiresAt = now.AddHours(24),
                    OrderItems = orderItems
                };

                // Add pending shipment
                var shipment = new Shipment
                {
                    Order = order,
                    Carrier = "Standard",
                    ServiceCode = shippingResult.TierName,
                    Status = (byte)ShipmentStatus.Pending,
                    CreatedAt = now
                };

                if (db is not DbContext dbContext)
                    throw new InvalidOperationException("Database context is not a DbContext.");

                using var transaction = await dbContext.Database.BeginTransactionAsync(ct);
                try
                {
                    db.Orders.Add(order);
                    db.Shipments.Add(shipment);

                    if (appliedCoupon != null)
                    {
                        appliedCoupon.IsRedeemed = true;
                        appliedCoupon.RedeemedBy = c.UserId;
                        appliedCoupon.RedeemedAt = now;
                        appliedCoupon.Promotion.RedemptionsCount++;

                        db.CouponRedemptions.Add(new CouponRedemption
                        {
                            CouponId = appliedCoupon.CouponId,
                            UserId = c.UserId,
                            RedeemedAt = now,
                            DiscountMinor = discount
                        });

                        // Note: To add OrderPromotion we need order.OrderId which is only generated after SaveChanges.
                        // We will do another SaveChanges below.
                    }

                    // Clear checked out cart items
                    db.CartItems.RemoveRange(selectedItems);

                    await db.SaveChangesAsync(ct); // Get order.OrderId

                    // Track recovery attribution if recovery emails were sent for this cart
                    var pendingRecoveryLogs = await db.CartRecoveryLogs
                        .Where(l => l.CartId == cart.CartId && !l.IsRecovered)
                        .ToListAsync(ct);

                    if (pendingRecoveryLogs.Count > 0)
                    {
                        foreach (var rlog in pendingRecoveryLogs)
                        {
                            rlog.IsRecovered = true;
                            rlog.RecoveredOrderId = order.OrderId;
                            rlog.RecoveredAt = now;
                        }
                        await db.SaveChangesAsync(ct);
                    }

                    if (appliedCoupon != null)
                    {
                        db.OrderPromotions.Add(new OrderPromotion
                        {
                            OrderId = order.OrderId,
                            PromotionId = appliedCoupon.PromotionId,
                            DiscountMinor = discount
                        });
                        await db.SaveChangesAsync(ct);
                    }

                    await transaction.CommitAsync(ct);

                    // Publish Integration Event to CRM (Decoupled In-Process Mediator)
                    try
                    {
                        await publisher.Publish(new OrderPlacedIntegrationEvent(
                            OrderId: order.OrderId,
                            OrderNumber: order.OrderNumber,
                            CustomerId: order.CustomerId,
                            UserId: c.UserId,
                            CustomerName: shipAddress?.RecipientName ?? (c.Email ?? "Khách hàng"),
                            CustomerEmail: c.Email,
                            CustomerPhone: shipAddress?.Phone,
                            TotalAmountMinor: total,
                            PlacedAt: now,
                            Channel: "Storefront"
                        ), ct);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[Integration Event Error] Failed to publish OrderPlacedIntegrationEvent: {ex.Message}");
                    }

                    // 5. Send Order Confirmation Email asynchronously
                    if (!string.IsNullOrWhiteSpace(c.Email))
                    {
                        order.ShipToAddress = shipAddress;

                        _ = Task.Run(async () =>
                        {
                            try
                            {
                                var html = emailTemplateService.BuildOrderConfirmationHtml(order);
                                await emailSender.SendEmailAsync(c.Email, $"[E-Commerce] Xác nhận đơn hàng #{order.OrderNumber}", html);
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"[Email Error] Failed to send order confirmation email: {ex.Message}");
                            }
                        });
                    }

                    return new Response(order.OrderId, order.OrderNumber);
                }
                catch (DbUpdateConcurrencyException)
                {
                    await transaction.RollbackAsync(ct);
                    throw new InvalidOperationException("Sản phẩm vừa có biến động tồn kho do người dùng khác đang đặt mua. Vui lòng kiểm tra và thử lại.");
                }
                catch (Exception)
                {
                    await transaction.RollbackAsync(ct);
                    throw;
                }
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/orders/checkout", async (
                    Request req,
                    IUserContext userContext,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var userId = userContext.UserId;
                    var email = userContext.Email;
                    if (string.IsNullOrEmpty(userId)) return Results.Unauthorized();

                    var res = await mediator.Send(new Command(
                        userId,
                        email ?? string.Empty,
                        req.ShipToAddressId,
                        req.BillToAddressId,
                        req.Notes,
                        req.CouponCode
                    ), ct);

                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("CreateOrderFromCart")
                .WithTags("Orders")
                .RequireAuthorization();
            }
        }
    }
}
