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
    public static class RemoveCartItem
    {
        public sealed record Command(string UserId, long CartItemId) : IRequest;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                var cart = await db.Carts.Include(x => x.CartItems)
                    .FirstOrDefaultAsync(x => x.UserId == c.UserId, ct);

                if (cart is null) return;

                var item = cart.CartItems.FirstOrDefault(i => i.CartItemId == c.CartItemId);
                if (item is null) return;

                cart.CartItems.Remove(item);
                cart.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync(ct);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                var handler = async (
                    long cartItemId,
                    IUserContext userContext,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var userId = userContext.UserId;
                    if (string.IsNullOrEmpty(userId))
                    {
                        return Results.Unauthorized();
                    }

                    await mediator.Send(new Command(userId, cartItemId), ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                };

                app.MapDelete("api/v1/me/cart/items/{cartItemId:long}", handler)
                    .WithName("RemoveCartItem")
                    .WithTags("Me")
                    .RequireAuthorization();

                // Backward compatibility alias
                app.MapDelete("api/v1/cart/items/{cartItemId:long}", handler)
                    .ExcludeFromDescription()
                    .RequireAuthorization();
            }
        }
    }
}
