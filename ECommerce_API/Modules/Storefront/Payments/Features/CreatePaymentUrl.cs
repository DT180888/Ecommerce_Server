using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_Application.Common.Interfaces;
using ECommerce_Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Payments.Features
{
    public static class CreatePaymentUrl
    {
        public sealed record Request(long OrderId, string ReturnUrl);

        public sealed record Response(string PaymentUrl);

        public sealed record Command(long OrderId, string ReturnUrl, string UserId) : IRequest<Response>;

        internal sealed class Handler(
            IApplicationDbContext db,
            IPaymentGateway paymentGateway) : IRequestHandler<Command, Response>
        {
            public async Task<Response> Handle(Command c, CancellationToken ct)
            {
                var order = await db.Orders
                    .Include(o => o.Payments)
                    .FirstOrDefaultAsync(o => o.OrderId == c.OrderId && o.UserId == c.UserId, ct);

                if (order is null)
                {
                    throw new InvalidOperationException("Order not found or access denied.");
                }

                if (order.Status != (byte)OrderStatus.Pending && order.Status != (byte)OrderStatus.AwaitingPayment)
                {
                    throw new InvalidOperationException("Order is not awaiting payment.");
                }

                var payment = await db.Payments
                    .FirstOrDefaultAsync(p => p.OrderId == c.OrderId && p.Status == (byte)PaymentStatus.Pending, ct);

                if (payment is null)
                {
                    payment = new ECommerce_Domain.Entities.Payment
                    {
                        OrderId = order.OrderId,
                        Provider = "SePay",
                        Status = (byte)PaymentStatus.Pending,
                        AmountMinor = order.TotalMinor ?? 0,
                        CreatedAt = DateTime.UtcNow
                    };
                    db.Payments.Add(payment);
                    await db.SaveChangesAsync(ct);
                }

                var paymentUrl = await paymentGateway.CreatePaymentUrlAsync(
                    order.OrderId,
                    payment.AmountMinor,
                    c.ReturnUrl
                );

                return new Response(paymentUrl);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                var handler = async (
                    Request req,
                    IUserContext userContext,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var userId = userContext.UserId;
                    if (string.IsNullOrEmpty(userId)) return Results.Unauthorized();

                    var res = await mediator.Send(new Command(req.OrderId, req.ReturnUrl, userId), ct);
                    return Results.Ok(ApiResponse.Success(res));
                };

                app.MapPost("api/v1/payments/create-url", handler)
                    .WithName("CreatePaymentUrl")
                    .WithTags("Payments")
                    .RequireAuthorization();

                app.MapPost("api/v1/payments/url", handler)
                    .WithTags("Payments")
                    .RequireAuthorization();

                // Backward compatibility alias
                app.MapPost("api/v1/payment/url", handler)
                    .ExcludeFromDescription()
                    .RequireAuthorization();
            }
        }
    }
}
