using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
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

namespace ECommerce_API.Modules.Ordering.Features.Orders
{
    public static class GetOrderDetail
    {
        public sealed record Response(
            long OrderId,
            string OrderNumber,
            byte Status,
            string Currency,
            long SubtotalMinor,
            long ShippingMinor,
            long DiscountMinor,
            long TaxMinor,
            long? TotalMinor,
            string? Notes,
            DateTime? ExpiresAt,
            DateTime CreatedAt,
            DateTime? PaidAt,
            DateTime? CompletedAt,
            string? Email,
            AddressDto? ShipToAddress,
            AddressDto? BillToAddress,
            List<OrderItemDto> Items,
            List<PaymentDto> Payments,
            List<ShipmentDto> Shipments
        );

        public sealed record AddressDto(
            long AddressId,
            string RecipientName,
            string? Phone,
            string Line1,
            string? Line2,
            string City,
            string? State,
            string? PostalCode,
            string Country
        );

        public sealed record OrderItemDto(
            long OrderItemId,
            long SkuId,
            string ProductName,
            string? SkuName,
            int Qty,
            long UnitPriceMinor,
            long DiscountMinor,
            long TaxMinor,
            long? LineTotalMinor
        );

        public sealed record PaymentDto(
            long PaymentId,
            string Provider,
            string? ProviderRef,
            long AmountMinor,
            byte Status,
            DateTime? PaidAt,
            DateTime CreatedAt
        );

        public sealed record ShipmentDto(
            long ShipmentId,
            string Carrier,
            string? ServiceCode,
            string? TrackingNumber,
            byte Status,
            DateTime? ShippedAt,
            DateTime? DeliveredAt,
            DateTime CreatedAt
        );

        public sealed record Query(long OrderId, string UserId) : IRequest<Response>;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Query, Response>
        {
            public async Task<Response> Handle(Query q, CancellationToken ct)
            {
                var order = await db.Orders
                    .AsNoTracking()
                    .Include(o => o.ShipToAddress)
                    .Include(o => o.BillToAddress)
                    .Include(o => o.OrderItems)
                    .Include(o => o.Payments)
                    .Include(o => o.Shipments)
                    .FirstOrDefaultAsync(o => o.OrderId == q.OrderId && o.UserId == q.UserId, ct);

                if (order is null)
                    throw new KeyNotFoundException("Order not found.");

                var shipAddress = order.ShipToAddress != null ? new AddressDto(
                    order.ShipToAddress.AddressId,
                    order.ShipToAddress.RecipientName,
                    order.ShipToAddress.Phone,
                    order.ShipToAddress.Line1,
                    order.ShipToAddress.Line2,
                    order.ShipToAddress.City,
                    order.ShipToAddress.State,
                    order.ShipToAddress.PostalCode,
                    order.ShipToAddress.Country
                ) : null;

                var billAddress = order.BillToAddress != null ? new AddressDto(
                    order.BillToAddress.AddressId,
                    order.BillToAddress.RecipientName,
                    order.BillToAddress.Phone,
                    order.BillToAddress.Line1,
                    order.BillToAddress.Line2,
                    order.BillToAddress.City,
                    order.BillToAddress.State,
                    order.BillToAddress.PostalCode,
                    order.BillToAddress.Country
                ) : null;

                return new Response(
                    order.OrderId,
                    order.OrderNumber,
                    order.Status,
                    order.Currency,
                    order.SubtotalMinor,
                    order.ShippingMinor,
                    order.DiscountMinor,
                    order.TaxMinor,
                    order.TotalMinor,
                    order.Notes,
                    order.ExpiresAt,
                    order.CreatedAt,
                    order.PaidAt,
                    order.CompletedAt,
                    order.Email,
                    shipAddress,
                    billAddress,
                    order.OrderItems.Select(oi => new OrderItemDto(
                        oi.OrderItemId,
                        oi.SkuId,
                        oi.ProductName,
                        oi.SkuName,
                        oi.Qty,
                        oi.UnitPriceMinor,
                        oi.DiscountMinor,
                        oi.TaxMinor,
                        oi.LineTotalMinor
                    )).ToList(),
                    order.Payments.Select(p => new PaymentDto(
                        p.PaymentId,
                        p.Provider,
                        p.ProviderRef,
                        p.AmountMinor,
                        p.Status,
                        p.PaidAt,
                        p.CreatedAt
                    )).ToList(),
                    order.Shipments.Select(s => new ShipmentDto(
                        s.ShipmentId,
                        s.Carrier,
                        s.ServiceCode,
                        s.TrackingNumber,
                        s.Status,
                        s.ShippedAt,
                        s.DeliveredAt,
                        s.CreatedAt
                    )).ToList()
                );
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/v1/orders/{id:long}", async (
                    long id,
                    IUserContext userContext,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var userId = userContext.UserId;
                    if (string.IsNullOrEmpty(userId)) return Results.Unauthorized();

                    var res = await mediator.Send(new Query(id, userId), ct);
                    return Results.Ok(ApiResponse.Success(res));
                })
                .WithName("GetOrderDetail")
                .WithTags("Orders")
                .RequireAuthorization();
            }
        }
    }
}
