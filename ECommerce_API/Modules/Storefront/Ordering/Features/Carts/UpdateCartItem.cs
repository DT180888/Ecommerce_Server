using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_Application.Common.Interfaces;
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

namespace ECommerce_API.Modules.Ordering.Features.Carts
{
    public static class UpdateCartItem
    {
        public sealed record Request(int Quantity, bool? IsSelected);

        public sealed record Command(string UserId, long CartItemId, int Quantity, bool? IsSelected) : IRequest;

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.UserId)
                    .NotEmpty();

                RuleFor(x => x.CartItemId)
                    .GreaterThan(0);

                RuleFor(x => x.Quantity)
                    .GreaterThanOrEqualTo(1)
                    .LessThanOrEqualTo(20);
            }
        }

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                if (c.Quantity < 1) throw new InvalidOperationException("Quantity must be >= 1.");

                var cart = await db.Carts
                    .Include(x => x.CartItems)
                    .FirstOrDefaultAsync(x => x.UserId == c.UserId, ct)
                    ?? throw new InvalidOperationException("Cart not found.");

                var item = cart.CartItems.FirstOrDefault(i => i.CartItemId == c.CartItemId)
                    ?? throw new InvalidOperationException("Item not found.");

                item.Quantity = c.Quantity;
                if (c.IsSelected.HasValue) item.IsSelected = c.IsSelected.Value; 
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
                    Request req,
                    IUserContext userContext,
                    ISender mediator,
                    CancellationToken ct) =>
                {
                    var userId = userContext.UserId;
                    if (string.IsNullOrEmpty(userId))
                    {
                        return Results.Unauthorized();
                    }

                    await mediator.Send(new Command(userId, cartItemId, req.Quantity, req.IsSelected), ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                };

                app.MapPut("api/v1/me/cart/items/{cartItemId:long}", handler)
                    .WithName("UpdateCartItem")
                    .WithTags("Me")
                    .RequireAuthorization();

                // Backward compatibility alias
                app.MapPut("api/v1/cart/items/{cartItemId:long}", handler)
                    .ExcludeFromDescription()
                    .RequireAuthorization();
            }
        }
    }
}
