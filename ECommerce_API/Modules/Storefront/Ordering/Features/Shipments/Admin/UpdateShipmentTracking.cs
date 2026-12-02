using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_API.Common.Security;
using ECommerce_Domain.Enums;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Ordering.Features.Shipments
{
    public static class UpdateShipmentTracking
    {
        public sealed record Request(
            string Carrier,
            string TrackingNumber,
            byte Status
        );

        public sealed record Command(
            long ShipmentId,
            string Carrier,
            string TrackingNumber,
            byte Status
        ) : IRequest;

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.ShipmentId).GreaterThan(0);
                RuleFor(x => x.Carrier).NotEmpty().MaximumLength(100);
                RuleFor(x => x.TrackingNumber).NotEmpty().MaximumLength(100);
                RuleFor(x => x.Status).Must(s => Enum.IsDefined(typeof(ShipmentStatus), s))
                    .WithMessage("Invalid shipment status.");
            }
        }

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                var shipment = await db.Shipments
                    .Include(s => s.Order)
                    .FirstOrDefaultAsync(s => s.ShipmentId == c.ShipmentId, ct);

                if (shipment is null)
                    throw new KeyNotFoundException("Shipment not found.");

                var newStatus = (ShipmentStatus)c.Status;
                var now = DateTime.UtcNow;

                if (db is not DbContext dbContext)
                    throw new InvalidOperationException("Database context is not a DbContext.");

                using var transaction = await dbContext.Database.BeginTransactionAsync(ct);
                try
                {
                    shipment.Carrier = c.Carrier.Trim();
                    shipment.TrackingNumber = c.TrackingNumber.Trim();
                    shipment.Status = c.Status;

                    if (newStatus == ShipmentStatus.Shipped)
                    {
                        shipment.ShippedAt = now;
                        if (shipment.Order != null && shipment.Order.Status < (byte)OrderStatus.Shipped)
                        {
                            shipment.Order.Status = (byte)OrderStatus.Shipped;
                        }
                    }
                    else if (newStatus == ShipmentStatus.Delivered)
                    {
                        shipment.DeliveredAt = now;
                        if (shipment.Order != null)
                        {
                            shipment.Order.Status = (byte)OrderStatus.Delivered;
                        }
                    }

                    await db.SaveChangesAsync(ct);
                    await transaction.CommitAsync(ct);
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
                app.MapPatch("api/v1/admin/shipments/{id:long}/tracking", async (
                    long id,
                    Request req,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    await mediator.Send(new Command(id, req.Carrier, req.TrackingNumber, req.Status), ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                })
                .WithName("UpdateShipmentTracking")
                .WithTags("Shipments")
                .RequireAuthorization(Permissions.Orders.Edit);
            }
        }
    }
}
