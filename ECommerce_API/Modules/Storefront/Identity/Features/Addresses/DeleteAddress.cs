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

namespace ECommerce_API.Modules.Identity.Features.Addresses
{
    public static class DeleteAddress
    {
        public sealed record Command(long AddressId) : IRequest;

        internal sealed class Handler(IApplicationDbContext db, IUserContext user)
            : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                var uid = user.UserId ?? throw new UnauthorizedAccessException();
                var now = DateTime.UtcNow;

                var addr = await db.UserAddresses
                    .FirstOrDefaultAsync(a => a.AddressId == c.AddressId && a.UserId == uid && !a.IsDeleted, ct);

                if (addr is null)
                    throw new KeyNotFoundException("Address not found.");

                addr.IsDeleted = true;
                addr.IsDefault = false;
                addr.UpdatedAt = now;
                addr.UpdatedBy = uid;

                await db.SaveChangesAsync(ct);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                var handler = async (long id, ISender mediator, CancellationToken ct) =>
                {
                    await mediator.Send(new Command(id), ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                };

                app.MapDelete("api/v1/me/addresses/{id:long}", handler)
                    .WithName("DeleteAddress")
                    .WithTags("Me")
                    .RequireAuthorization();

                // Backward compatibility alias
                app.MapDelete("api/v1/addresses/{id:long}", handler)
                    .ExcludeFromDescription()
                    .RequireAuthorization();
            }
        }
    }
}
