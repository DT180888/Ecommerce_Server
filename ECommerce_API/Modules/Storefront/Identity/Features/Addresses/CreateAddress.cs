using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Identity.Features.Addresses
{
    public static class CreateAddress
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
        ) : IRequest<long>;

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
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
            : IRequestHandler<Command, long>
        {
            public async Task<long> Handle(Command c, CancellationToken ct)
            {
                var uid = user.UserId ?? throw new UnauthorizedAccessException();
                var now = DateTime.UtcNow;

                if (c.IsDefault)
                {
                    await db.UserAddresses
                        .Where(a => a.UserId == uid && !a.IsDeleted && a.IsDefault)
                        .ExecuteUpdateAsync(
                            s => s.SetProperty(x => x.IsDefault, false)
                                  .SetProperty(x => x.UpdatedAt, now)
                                  .SetProperty(x => x.UpdatedBy, uid),
                            ct);
                }

                var entity = new ECommerce_Domain.Entities.UserAddress
                {
                    UserId = uid,
                    Label = c.Label?.Trim(),
                    RecipientName = c.RecipientName.Trim(),
                    Phone = c.Phone?.Trim(),
                    Line1 = c.Line1.Trim(),
                    Line2 = c.Line2?.Trim(),
                    City = c.City.Trim(),
                    State = c.State?.Trim(),
                    PostalCode = c.PostalCode?.Trim(),
                    Country = c.Country.Trim(),
                    IsDefault = c.IsDefault,
                    IsDeleted = false,
                    CreatedAt = now,
                    CreatedBy = uid
                };

                db.UserAddresses.Add(entity);
                await db.SaveChangesAsync(ct);
                return entity.AddressId;
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                var handler = async (Request req, ISender mediator, CancellationToken ct) =>
                {
                    var command = new Command(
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
                    var id = await mediator.Send(command, ct);
                    return Results.CreatedAtRoute("ListAddresses", new { id }, ApiResponse.Success(new { addressId = id }));
                };

                app.MapPost("api/v1/me/addresses", handler)
                    .WithName("CreateAddress")
                    .WithTags("Me")
                    .RequireAuthorization();

                // Backward compatibility alias
                app.MapPost("api/v1/addresses", handler)
                    .ExcludeFromDescription()
                    .RequireAuthorization();
            }
        }
    }
}
