using ECommerce_API.Common.Models;
using ECommerce_API.Common.Abstractions;
using ECommerce_Application.Common.Interfaces;
using ECommerce_Domain.Entities;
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

namespace ECommerce_API.Modules.Ordering.Features.Carts
{
    public static class MergeCart
    {
        public sealed record ItemRequest(long SkuId, int Quantity);
        public sealed record Request(List<ItemRequest> Items);

        public sealed record Command(string UserId, List<ItemRequest> Items) : IRequest;

        internal sealed class Handler(IApplicationDbContext db) : IRequestHandler<Command>
        {
            public async Task Handle(Command c, CancellationToken ct)
            {
                if (c.Items is null || c.Items.Count == 0) return;

                var skuIds = c.Items.Select(x => x.SkuId).Distinct().ToList();
                var dictSkus = await db.ProductSkus
                    .AsNoTracking()
                    .Where(x => skuIds.Contains(x.Id))
                    .ToDictionaryAsync(x => x.Id, ct);

                var cart = await db.Carts
                    .Include(x => x.CartItems)
                    .FirstOrDefaultAsync(x => x.UserId == c.UserId, ct);

                if (cart is null)
                {
                    cart = new Cart
                    {
                        UserId = c.UserId,
                        Status = 1,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow,
                        CartItems = new List<CartItem>()
                    };
                    db.Carts.Add(cart);
                }

                foreach (var itemReq in c.Items)
                {
                    if (itemReq.Quantity <= 0) continue;
                    if (!dictSkus.TryGetValue(itemReq.SkuId, out var skuInfo)) continue;

                    var existed = cart.CartItems.FirstOrDefault(i => i.SkuId == itemReq.SkuId);

                    if (existed is null)
                    {
                        cart.CartItems.Add(new CartItem
                        {
                            SkuId = itemReq.SkuId,
                            Quantity = itemReq.Quantity,
                            PriceMinorSnapshot = skuInfo.PriceMinor,
                            AddedAt = DateTime.UtcNow,
                            IsSelected = true
                        });
                    }
                    else
                    {
                        existed.Quantity += itemReq.Quantity;
                    }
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

                    if (req.Items == null || req.Items.Count == 0)
                    {
                        return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                    }

                    await mediator.Send(new Command(userId, req.Items), ct);
                    return Results.Ok(ApiResponse.Success("Thao tác thành công"));
                };

                app.MapPost("api/v1/me/cart/merge", handler)
                    .WithName("MergeCart")
                    .WithTags("Me")
                    .RequireAuthorization();

                // Backward compatibility alias
                app.MapPost("api/v1/cart/merge", handler)
                    .ExcludeFromDescription()
                    .RequireAuthorization();
            }
        }
    }
}
