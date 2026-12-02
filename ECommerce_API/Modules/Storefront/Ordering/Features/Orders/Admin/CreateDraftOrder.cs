using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Contracts.Events;
using ECommerce_API.Common.Models;
using ECommerce_API.Common.Security;
using ECommerce_Application.Common.Interfaces;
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

namespace ECommerce_API.Modules.Ordering.Features.Orders.Admin
{
    public static class CreateDraftOrder
    {
        public sealed record DraftOrderItemRequest(
            long SkuId,
            int Quantity,
            long? CustomUnitPriceMinor = null
        );

        public sealed record Request(
            string? CustomerId,
            string CustomerName,
            string? CustomerPhone,
            string? CustomerEmail,
            string? ShippingAddress,
            string? Notes,
            List<DraftOrderItemRequest> Items,
            long ShippingFeeMinor = 0,
            long DiscountMinor = 0,
            string PaymentMethod = "Cash",
            bool IsPaid = true
        );

        public sealed record Command(
            string? CustomerId,
            string CustomerName,
            string? CustomerPhone,
            string? CustomerEmail,
            string? ShippingAddress,
            string? Notes,
            List<DraftOrderItemRequest> Items,
            long ShippingFeeMinor,
            long DiscountMinor,
            string PaymentMethod,
            bool IsPaid
        ) : IRequest<Response>;

        public sealed record Response(long OrderId, string OrderNumber, long TotalMinor);

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.CustomerName).NotEmpty().WithMessage("Tên khách hàng không được để trống.");
                RuleFor(x => x.Items).NotEmpty().WithMessage("Đơn hàng phải có ít nhất 1 sản phẩm.");
                RuleForEach(x => x.Items).ChildRules(item =>
                {
                    item.RuleFor(i => i.SkuId).GreaterThan(0).WithMessage("Mã SKU không hợp lệ.");
                    item.RuleFor(i => i.Quantity).GreaterThan(0).WithMessage("Số lượng sản phẩm phải lớn hơn 0.");
                });
            }
        }

        internal sealed class Handler(IApplicationDbContext db, IPublisher publisher) : IRequestHandler<Command, Response>
        {
            public async Task<Response> Handle(Command c, CancellationToken ct)
            {
                var now = DateTime.UtcNow;

                // 1. Fetch SKUs
                var skuIds = c.Items.Select(x => x.SkuId).Distinct().ToList();
                var skus = await db.ProductSkus
                    .Include(s => s.Product)
                    .Where(s => skuIds.Contains(s.Id) && s.IsActive)
                    .ToDictionaryAsync(s => s.Id, ct);

                var inventories = await db.Inventories
                    .Where(i => skuIds.Contains(i.SkuId))
                    .ToDictionaryAsync(i => i.SkuId, ct);

                // 2. Validate stock and build order items
                var orderItems = new List<OrderItem>();
                long subtotal = 0;

                foreach (var reqItem in c.Items)
                {
                    if (!skus.TryGetValue(reqItem.SkuId, out var sku))
                        throw new InvalidOperationException($"Không tìm thấy hoặc SKU #{reqItem.SkuId} đang bị vô hiệu hóa.");

                    if (!inventories.TryGetValue(reqItem.SkuId, out var inv))
                        throw new InvalidOperationException($"Không tìm thấy bản ghi tồn kho cho SKU {sku.SkuCode}.");

                    var available = inv.QuantityOnHand - inv.QuantityReserved;
                    if (available < reqItem.Quantity)
                    {
                        throw new InvalidOperationException(
                            $"Không đủ hàng trong kho cho SKU '{sku.SkuCode}'. Khả dụng: {available}, Yêu cầu: {reqItem.Quantity}");
                    }

                    var unitPrice = reqItem.CustomUnitPriceMinor ?? sku.PriceMinor;
                    var lineTotal = unitPrice * reqItem.Quantity;
                    subtotal += lineTotal;

                    orderItems.Add(new OrderItem
                    {
                        SkuId = sku.Id,
                        ProductName = sku.Product?.Name ?? sku.SkuCode,
                        SkuName = sku.SkuCode,
                        Qty = reqItem.Quantity,
                        UnitPriceMinor = unitPrice,
                        DiscountMinor = 0,
                        TaxMinor = 0,
                        LineTotalMinor = lineTotal
                    });

                    // Cập nhật kho: Nếu thanh toán ngay tại quầy -> trừ trực tiếpOnHand; nếu đơn chờ -> tăng Reserved
                    if (c.IsPaid)
                    {
                        inv.QuantityOnHand -= reqItem.Quantity;
                    }
                    else
                    {
                        inv.QuantityReserved += reqItem.Quantity;
                    }
                    inv.UpdatedAt = now;
                }

                var discount = Math.Max(0, c.DiscountMinor);
                if (discount > subtotal) discount = subtotal;

                var shipping = Math.Max(0, c.ShippingFeeMinor);
                var total = subtotal - discount + shipping;

                // Resolve CustomerId if existing
                long? customerId = null;
                if (!string.IsNullOrEmpty(c.CustomerId) && long.TryParse(c.CustomerId, out var parsedCid))
                {
                    customerId = parsedCid;
                }
                else if (!string.IsNullOrEmpty(c.CustomerEmail) || !string.IsNullOrEmpty(c.CustomerPhone))
                {
                    var existingCustomer = await db.Customers.FirstOrDefaultAsync(cu =>
                        (!string.IsNullOrEmpty(c.CustomerEmail) && cu.Email == c.CustomerEmail) ||
                        (!string.IsNullOrEmpty(c.CustomerPhone) && cu.Phone == c.CustomerPhone), ct);
                    if (existingCustomer != null)
                    {
                        customerId = existingCustomer.CustomerId;
                    }
                }

                // 3. Create Order
                var orderNumber = $"POS-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";
                var order = new Order
                {
                    OrderNumber = orderNumber,
                    CustomerId = customerId,
                    UserId = c.CustomerId,
                    Email = c.CustomerEmail,
                    Status = c.IsPaid ? (byte)OrderStatus.Completed : (byte)OrderStatus.Pending,
                    Currency = "VND",
                    SubtotalMinor = subtotal,
                    DiscountMinor = discount,
                    ShippingMinor = shipping,
                    TaxMinor = 0,
                    TotalMinor = total,
                    PaidAt = c.IsPaid ? now : null,
                    CompletedAt = c.IsPaid ? now : null,
                    CreatedAt = now,
                    Notes = $"[Bán tại quầy] Khách: {c.CustomerName} | SĐT: {c.CustomerPhone ?? "N/A"} | ĐC: {c.ShippingAddress ?? "Tại quầy"} | Ghi chú: {c.Notes ?? "Không"}",
                    OrderItems = orderItems
                };

                // 4. Create Shipment
                var shipment = new Shipment
                {
                    Order = order,
                    Carrier = string.IsNullOrWhiteSpace(c.ShippingAddress) || c.ShippingAddress.Contains("quầy", StringComparison.OrdinalIgnoreCase)
                        ? "Tại quầy (POS)"
                        : "Giao hàng",
                    ServiceCode = "Standard",
                    Status = c.IsPaid ? (byte)ShipmentStatus.Delivered : (byte)ShipmentStatus.Pending,
                    CreatedAt = now
                };

                // 5. Create Payment if already paid
                if (c.IsPaid)
                {
                    var payment = new Payment
                    {
                        Order = order,
                        Provider = string.IsNullOrWhiteSpace(c.PaymentMethod) ? "Tiền mặt" : c.PaymentMethod,
                        AmountMinor = total,
                        Status = (byte)PaymentStatus.Paid,
                        PaidAt = now,
                        CreatedAt = now
                    };
                    db.Payments.Add(payment);
                }

                if (db is not DbContext dbContext)
                    throw new InvalidOperationException("DbContext invalid.");

                using var transaction = await dbContext.Database.BeginTransactionAsync(ct);
                try
                {
                    db.Orders.Add(order);
                    db.Shipments.Add(shipment);

                    await db.SaveChangesAsync(ct);
                    await transaction.CommitAsync(ct);

                    // Publish Integration Event to CRM (Decoupled In-Process Mediator)
                    try
                    {
                        await publisher.Publish(new OrderPlacedIntegrationEvent(
                            OrderId: order.OrderId,
                            OrderNumber: order.OrderNumber,
                            CustomerId: order.CustomerId,
                            UserId: order.UserId,
                            CustomerName: c.CustomerName,
                            CustomerEmail: c.CustomerEmail,
                            CustomerPhone: c.CustomerPhone,
                            TotalAmountMinor: total,
                            PlacedAt: now,
                            Channel: "POS"
                        ), ct);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[Integration Event Error] Failed to publish OrderPlacedIntegrationEvent: {ex.Message}");
                    }
                }
                catch
                {
                    await transaction.RollbackAsync(ct);
                    throw;
                }

                return new Response(order.OrderId, order.OrderNumber, total);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("api/v1/admin/orders", async (Request req, ISender mediator, CancellationToken ct) =>
                {
                    var command = new Command(
                        req.CustomerId,
                        req.CustomerName,
                        req.CustomerPhone,
                        req.CustomerEmail,
                        req.ShippingAddress,
                        req.Notes,
                        req.Items,
                        req.ShippingFeeMinor,
                        req.DiscountMinor,
                        req.PaymentMethod,
                        req.IsPaid
                    );

                    var res = await mediator.Send(command, ct);
                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("CreateDraftOrder")
                .WithTags("Orders")
                .RequireAuthorization(Permissions.Orders.Create);
            }
        }
    }
}

