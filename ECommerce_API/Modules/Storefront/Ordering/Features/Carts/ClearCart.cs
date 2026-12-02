using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ECommerce_API.Modules.Ordering.Features.Carts
{
    public static class ClearCart
    {
        public sealed record Command(string UserId) : IRequest;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                var cart = await db.Carts.Include(x => x.CartItems)
                    .FirstOrDefaultAsync(x => x.UserId == c.UserId, ct);
                if (cart is null) return;

                cart.CartItems.Clear();
                cart.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync(ct);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                var handler = async (
                    IUserContext userContext,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var userId = userContext.UserId;
                    if (string.IsNullOrEmpty(userId))
                    {
                        return Results.Unauthorized();
                    }

                    await mediator.Send(new Command(userId), ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                };

                app.MapDelete("api/v1/me/cart", handler)
                    .WithName("ClearCart")
                    .WithTags("Me")
                    .RequireAuthorization();

                // Backward compatibility alias
                app.MapDelete("api/v1/cart", handler)
                    .ExcludeFromDescription()
                    .RequireAuthorization();
            }
        }
    }
}
