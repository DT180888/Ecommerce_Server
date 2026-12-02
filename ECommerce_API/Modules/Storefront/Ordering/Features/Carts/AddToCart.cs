using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_Application.Common.Interfaces;
using ECommerce_Domain.Entities;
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
    public static class AddToCart
    {
        public sealed record Request(long SkuId, int Quantity);

        public sealed record Command(string UserId, long SkuId, int Quantity) : IRequest;

        public sealed class Validator : AbstractValidator<Command>
        {
            public Validator()
            {
                RuleFor(x => x.UserId)
                    .NotEmpty();

                RuleFor(x => x.SkuId)
                    .GreaterThan(0);

                RuleFor(x => x.Quantity)
                    .GreaterThanOrEqualTo(1)
                    .LessThanOrEqualTo(20)  
                    .WithMessage("Quantity must be between 1 and 20.");
            }
        }

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                if (c.Quantity < 1) throw new InvalidOperationException("Quantity must be >= 1.");

                var sku = await db.ProductSkus
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Id == c.SkuId, ct)
                    ?? throw new InvalidOperationException("SKU not found.");

                var cart = await db.Carts.Include(x => x.CartItems)
                    .FirstOrDefaultAsync(x => x.UserId == c.UserId, ct);

                if (cart is null)
                {
                    cart = new Cart
                    {
                        UserId = c.UserId,
                        Status = 1, // Active
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };
                    db.Carts.Add(cart);
                    await db.SaveChangesAsync(ct);
                }

                var existed = cart.CartItems.FirstOrDefault(i => i.SkuId == c.SkuId);
                if (existed is null)
                {
                    cart.CartItems.Add(new CartItem
                    {
                        CartId = cart.CartId,
                        SkuId = c.SkuId,
                        Quantity = c.Quantity,
                        PriceMinorSnapshot = sku.PriceMinor,
                        AddedAt = DateTime.UtcNow,
                        IsSelected = true
                    });
                }
                else
                {
                    existed.Quantity += c.Quantity;
                }

                cart.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync(ct);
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
                    if (string.IsNullOrEmpty(userId))
                    {
                        return Results.Unauthorized();
                    }

                    await mediator.Send(new Command(userId, req.SkuId, req.Quantity), ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                };

                app.MapPost("api/v1/me/cart/items", handler)
                    .WithName("AddToCart")
                    .WithTags("Me")
                    .RequireAuthorization();

                // Backward compatibility alias
                app.MapPost("api/v1/cart/items", handler)
                    .ExcludeFromDescription()
                    .RequireAuthorization();
            }
        }
    }
}
