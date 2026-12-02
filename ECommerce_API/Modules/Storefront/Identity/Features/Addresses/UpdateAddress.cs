using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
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

namespace ECommerce_API.Modules.Identity.Features.Addresses
{
    public static class UpdateAddress
    {
        public sealed record Request(
            string? Label,
            string RecipientName,
            string? Phone,
            string Line1,
            string? Line2,
            string City,
            string? State,
            string? PostalCode,
            string Country,
            bool IsDefault
        );

        public sealed record Command(
            long AddressId,
            string? Label,
            string RecipientName,
            string? Phone,
            string Line1,
            string? Line2,
            string City,
            string? State,
            string? PostalCode,
            string Country,
            bool IsDefault
        ) : IRequest;

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.AddressId).GreaterThan(0);
                RuleFor(x => x.RecipientName).NotEmpty().MaximumLength(128);
                RuleFor(x => x.Line1).NotEmpty().MaximumLength(256);
                RuleFor(x => x.City).NotEmpty().MaximumLength(128);
                RuleFor(x => x.Country).NotEmpty().MaximumLength(64);

                RuleFor(x => x.Label).MaximumLength(64);
                RuleFor(x => x.Phone).MaximumLength(20);
                RuleFor(x => x.Line2).MaximumLength(256);
                RuleFor(x => x.State).MaximumLength(64);
                RuleFor(x => x.PostalCode).MaximumLength(32);
            }
        }

        internal sealed class Handler(IApplicationDbContext db, IUserContext user)
            : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                var uid = user.UserId ?? throw new UnauthorizedAccessException();
                var now = DateTime.UtcNow;

                var addr = await db.UserAddresses
                    .FirstOrDefaultAsync(a => a.AddressId == c.AddressId && a.UserId == uid && !a.IsDeleted, ct)
                    ?? throw new KeyNotFoundException("Address not found.");

                if (c.IsDefault && !addr.IsDefault)
                {
                    await db.UserAddresses
                        .Where(a => a.UserId == uid && !a.IsDeleted && a.IsDefault && a.AddressId != c.AddressId)
                        .ExecuteUpdateAsync(
                            s => s.SetProperty(x => x.IsDefault, false)
                                  .SetProperty(x => x.UpdatedAt, now)
                                  .SetProperty(x => x.UpdatedBy, uid),
                            ct);
                }

                addr.Label = c.Label?.Trim();
                addr.RecipientName = c.RecipientName.Trim();
                addr.Phone = c.Phone?.Trim();
                addr.Line1 = c.Line1.Trim();
                addr.Line2 = c.Line2?.Trim();
                addr.City = c.City.Trim();
                addr.State = c.State?.Trim();
                addr.PostalCode = c.PostalCode?.Trim();
                addr.Country = c.Country.Trim();
                addr.IsDefault = c.IsDefault;
                addr.UpdatedAt = now;
                addr.UpdatedBy = uid;

                await db.SaveChangesAsync(ct);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                var handler = async (long id, Request req, ISender mediator, CancellationToken ct) =>
                {
                    var command = new Command(
                        id,
                        req.Label,
                        req.RecipientName,
                        req.Phone,
                        req.Line1,
                        req.Line2,
                        req.City,
                        req.State,
                        req.PostalCode,
                        req.Country,
                        req.IsDefault
                    );
                    await mediator.Send(command, ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                };

                app.MapPut("api/v1/me/addresses/{id:long}", handler)
                    .WithName("UpdateAddress")
                    .WithTags("Me")
                    .RequireAuthorization();

                // Backward compatibility alias
                app.MapPut("api/v1/addresses/{id:long}", handler)
                    .ExcludeFromDescription()
                    .RequireAuthorization();
            }
        }
    }
}
